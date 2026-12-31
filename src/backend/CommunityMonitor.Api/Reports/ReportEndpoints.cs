using System.Security.Claims;
using CommunityMonitor.Api.Configuration;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using CommunityMonitor.Api.Domain;
using CommunityMonitor.Api.Storage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Api.Reports;

public static class ReportEndpoints
{
    private static readonly string[] AllowedContentTypes =
        ["image/jpeg", "image/png", "image/webp", "application/pdf"];

    private const int MaxEvidencePerReport = 10;
    private const long MaxEvidenceBytes = 10 * 1024 * 1024;

    public static void MapReportEndpoints(this IEndpointRouteBuilder routes)
    {
        var reports = routes.MapGroup("/api/reports").RequireAuthorization();
        reports.MapPost("/", CreateReport).RequireRateLimiting("reports");
        reports.MapGet("/mine", GetMine);
        reports.MapPost("/{id:guid}/promote", Promote);
        reports.MapPost("/{id:guid}/resolve", Resolve);
        reports.MapPost("/{id:guid}/visibility", SetVisibility);
        reports.MapPost("/{id:guid}/evidence/presign", PresignEvidence).RequireRateLimiting("reports");
        reports.MapPost("/{id:guid}/evidence", RegisterEvidence);
        reports.MapPost("/{id:guid}/vote", CastVote).RequireRateLimiting("reports");
        reports.MapDelete("/{id:guid}/vote", RemoveVote);
        reports.MapGet("/votes/mine", GetMyVotes);

        var pub = routes.MapGroup("/api/public");
        pub.MapGet("/reports", GetPublicReports);
        pub.MapGet("/categories", GetCategories);
        pub.MapGet("/map/points", GetMapPoints);
        pub.MapGet("/map/zones", GetMapZones);
        pub.MapGet("/map/report-zones", GetReportZones);
    }

    private static Guid? CurrentUserId(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    internal static double TrustWeight(int level) => level switch
    {
        >= 3 => 2.0,
        2 => 1.5,
        _ => 1.0,
    };

    internal static double StatusFactor(ReportStatus status) => status switch
    {
        ReportStatus.RESOLVED => 0.0,
        ReportStatus.AUTHORITY => 1.5,
        _ => 1.0,
    };

    private static IResult? ValidateCreateReportRequest(CreateReportRequest request, ReportCategory category, AppOptions area)
    {
        if (string.IsNullOrWhiteSpace(request.Description) || request.Description.Length > 2000)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["description"] = ["Description required, max 2000 chars"] });
        if (request.Lat is < -90 or > 90 || request.Lng is < -180 or > 180)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["location"] = ["Invalid coordinates"] });
        if (request.Lat < area.ServiceAreaMinLat || request.Lat > area.ServiceAreaMaxLat
            || request.Lng < area.ServiceAreaMinLng || request.Lng > area.ServiceAreaMaxLng)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["location"] = ["Outside service area"] });
        if (category.Key != "internet" && request.Provider is not null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["provider"] = ["Provider only applies to internet reports"] });
        if (request.Provider is { Length: > 64 })
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["provider"] = ["Provider max 64 chars"] });
        return null;
    }

    internal static async Task<IResult?> CheckReportLimitsAndDuplicatesAsync(
        AppDbContext db, User user, ReportCategory category,
        CreateReportRequest request, AppOptions limits, DateTimeOffset dayStart, CancellationToken ct)
    {
        var todaysReports = await db.Reports
            .Where(r => r.UserId == user.Id && r.CreatedAt >= dayStart)
            .Select(r => new { r.Id, r.CategoryId, r.Status, Lat = r.Geom.Y, Lng = r.Geom.X })
            .ToListAsync(ct);

        if (todaysReports.Count >= limits.ReportsPerDay)
            return Results.Json(
                new { error = "daily_report_limit", limit = limits.ReportsPerDay },
                statusCode: StatusCodes.Status429TooManyRequests);

        if (user.Phone is not null)
        {
            var phoneCount = await db.Reports
                .CountAsync(r => r.CreatedAt >= dayStart && r.User.Phone == user.Phone, ct);
            if (phoneCount >= limits.ReportsPerDayPerPhone)
                return Results.Json(
                    new { error = "daily_phone_report_limit", limit = limits.ReportsPerDayPerPhone },
                    statusCode: StatusCodes.Status429TooManyRequests);
        }

        var duplicate = todaysReports.FirstOrDefault(r =>
            r.CategoryId == category.Id
            && r.Status != ReportStatus.RESOLVED
            && GeoMath.DistanceMeters(request.Lat, request.Lng, r.Lat, r.Lng)
                <= limits.ReportDuplicateRadiusMeters);
        if (duplicate is not null)
            return Results.Conflict(new { error = "duplicate_report", reportId = duplicate.Id });

        return null;
    }

    private static async Task<IResult> CreateReport(
        CreateReportRequest request,
        HttpContext http,
        ClaimsPrincipal principal,
        AppDbContext db,
        CommunityMonitor.Api.Auth.IRecaptchaVerifier captcha,
        IOptions<AppOptions> appOptions)
    {
        var ct = http.RequestAborted;
        var userId = CurrentUserId(principal);
        if (userId is null)
            return Results.Unauthorized();

        var captchaOk = await captcha.VerifyAsync(
            http.Request.Headers["X-Recaptcha-Token"].FirstOrDefault(),
            "report_submit",
            http.Connection.RemoteIpAddress?.ToString(),
            ct);
        if (!captchaOk)
            return Results.Json(new { error = "captcha_failed" }, statusCode: StatusCodes.Status400BadRequest);

        var user = await db.Users.FindAsync([userId.Value], ct);
        if (user is null)
            return Results.Unauthorized();

        var category = await db.ReportCategories.FirstOrDefaultAsync(c => c.Key == request.CategoryKey, ct);
        if (category is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["categoryKey"] = ["Unknown category"] });

        var area = appOptions.Value;
        if (ValidateCreateReportRequest(request, category, area) is { } validationError)
            return validationError;

        SeverityOption? severity = null;
        if (request.SeverityKey is not null)
        {
            severity = await db.SeverityOptions
                .FirstOrDefaultAsync(s => s.CategoryId == category.Id && s.Key == request.SeverityKey, ct);
            if (severity is null)
                return Results.ValidationProblem(new Dictionary<string, string[]> { ["severityKey"] = ["Unknown severity for category"] });
        }

        var limits = appOptions.Value;
        var now = DateTimeOffset.UtcNow;
        var dayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);

        if (await CheckReportLimitsAndDuplicatesAsync(db, user, category, request, limits, dayStart, ct) is { } limitError)
            return limitError;

        var report = new Report
        {
            Id = Guid.NewGuid(),
            UserId = userId.Value,
            CategoryId = category.Id,
            SeverityOption = severity,
            Geom = new Point(request.Lng, request.Lat) { SRID = 4326 },
            Description = request.Description.Trim(),
            Provider = category.Key == "internet" ? request.Provider?.Trim() : null,

            IsPublic = false,
        };
        db.Reports.Add(report);
        db.ReportStatusHistory.Add(new ReportStatusHistory
        {
            Id = Guid.NewGuid(),
            ReportId = report.Id,
            FromStatus = null,
            ToStatus = ReportStatus.SOCIAL,
            ActorUserId = userId.Value,
        });
        await db.SaveChangesAsync(ct);

        var count = await db.Reports.CountAsync(r => r.UserId == userId, ct);
        var level = UserLevel.Compute(count);
        if (user.Level != level)
        {
            user.Level = level;
            await db.SaveChangesAsync(ct);
        }

        return Results.Created($"/api/reports/{report.Id}", ToOwnedDto(report));
    }

    private static async Task<IResult> GetMine(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = CurrentUserId(principal);
        if (userId is null)
            return Results.Unauthorized();

        var reports = await db.Reports
            .Where(r => r.UserId == userId)
            .Include(r => r.Category)
            .Include(r => r.SeverityOption)
            .OrderByDescending(r => r.CreatedAt)
            .ToListAsync();
        return Results.Ok(reports.Select(ToOwnedDto));
    }

    private static async Task<IResult> Promote(
        Guid id, PromoteRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var (report, error) = await LoadOwned(id, principal, db);
        if (error is not null)
            return error;

        if (string.IsNullOrWhiteSpace(request.AuthorityFolio) || request.AuthorityFolio.Length > 64)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["authorityFolio"] = ["Folio required to report to authority, max 64 chars"] });
        var history = ReportStatusMachine.TryTransition(report!, ReportStatus.AUTHORITY, report!.UserId);
        if (history is null)
            return Results.Conflict(new { error = "invalid_transition", from = report.Status.ToString(), to = "AUTHORITY" });

        db.ReportStatusHistory.Add(history);
        report.AuthorityFolio = request.AuthorityFolio.Trim();
        await db.SaveChangesAsync();
        return Results.Ok(ToOwnedDto(report));
    }

    private static async Task<IResult> Resolve(Guid id, ClaimsPrincipal principal, AppDbContext db)
    {
        var (report, error) = await LoadOwned(id, principal, db);
        if (error is not null)
            return error;
        var history = ReportStatusMachine.TryTransition(report!, ReportStatus.RESOLVED, report!.UserId);
        if (history is null)
            return Results.Conflict(new { error = "invalid_transition", from = report.Status.ToString(), to = "RESOLVED" });

        db.ReportStatusHistory.Add(history);
        await db.SaveChangesAsync();
        return Results.Ok(ToOwnedDto(report));
    }

    private static async Task<IResult> SetVisibility(
        Guid id, VisibilityRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var (report, error) = await LoadOwned(id, principal, db);
        if (error is not null || report is null)
            return error ?? Results.NotFound();

        report.IsPublic = request.IsPublic;
        report.UpdatedAt = DateTimeOffset.UtcNow;
        await db.SaveChangesAsync();
        return Results.Ok(ToOwnedDto(report));
    }

    private static async Task<IResult> PresignEvidence(
        Guid id, PresignRequest request, ClaimsPrincipal principal, AppDbContext db, IEvidenceStorage storage)
    {
        var (report, error) = await LoadOwned(id, principal, db);
        if (error is not null || report is null)
            return error ?? Results.NotFound();
        if (!AllowedContentTypes.Contains(request.ContentType))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["contentType"] = ["Unsupported content type"] });
        if (!Enum.TryParse<EvidenceKind>(request.Kind, out var kind) || !Enum.IsDefined(kind))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["PHOTO or AUTHORITY_DOC required"] });
        if (await db.ReportEvidence.CountAsync(e => e.ReportId == report.Id) >= MaxEvidencePerReport)
            return Results.Json(new { error = "evidence_limit" },
                statusCode: StatusCodes.Status429TooManyRequests);

        var (url, key) = storage.CreateUploadUrl(report.Id, request.ContentType);
        return Results.Ok(new { url, key });
    }

    private static async Task<IResult> RegisterEvidence(
        Guid id, RegisterEvidenceRequest request, ClaimsPrincipal principal, AppDbContext db,
        IConfiguration config, IEvidenceStorage storage, CancellationToken ct)
    {
        var (report, error) = await LoadOwned(id, principal, db);
        if (error is not null || report is null)
            return error ?? Results.NotFound();
        var basePath = (config["AWS_BASE_PATH"] ?? string.Empty).Trim('/');
        var keyPrefix = $"{(basePath.Length > 0 ? basePath + "/" : string.Empty)}reports/{report.Id}/";
        if (request.Key.Length > 512 || !request.Key.StartsWith(keyPrefix, StringComparison.Ordinal))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["key"] = ["Key does not belong to this report"] });
        if (!AllowedContentTypes.Contains(request.ContentType))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["contentType"] = ["Unsupported content type"] });
        if (!Enum.TryParse<EvidenceKind>(request.Kind, out var kind) || !Enum.IsDefined(kind))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["kind"] = ["PHOTO or AUTHORITY_DOC required"] });
        if (await db.ReportEvidence.CountAsync(e => e.ReportId == report.Id, ct) >= MaxEvidencePerReport)
            return Results.Json(new { error = "evidence_limit" },
                statusCode: StatusCodes.Status429TooManyRequests);

        var meta = await storage.GetObjectMetaAsync(request.Key, ct);
        if (meta is null || meta.ContentLength > MaxEvidenceBytes
            || !AllowedContentTypes.Contains(meta.ContentType))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["key"] = ["Uploaded object missing, too large, or wrong content type"] });

        db.ReportEvidence.Add(new ReportEvidence
        {
            Id = Guid.NewGuid(),
            ReportId = report.Id,
            S3Key = request.Key,
            Kind = kind,
            ContentType = meta.ContentType,
        });
        await db.SaveChangesAsync(ct);
        return Results.Created();
    }

    private static async Task<IResult> CastVote(
        Guid id, VoteRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = CurrentUserId(principal);
        if (userId is null)
            return Results.Unauthorized();
        if (!Enum.TryParse<VoteKind>(request.Vote, true, out var kind) || !Enum.IsDefined(kind))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["vote"] = ["CONFIRM or DENY required"] });

        var report = await db.Reports.FindAsync(id);

        if (report is null || !report.IsPublic || report.HiddenByAdmin)
            return Results.NotFound();
        if (report.UserId == userId)
            return Results.Forbid();

        var vote = await db.ReportVotes.FirstOrDefaultAsync(v => v.ReportId == id && v.UserId == userId);
        if (vote is null)
        {
            var newVote = new ReportVote
            {
                Id = Guid.NewGuid(),
                ReportId = id,
                UserId = userId.Value,
                Vote = kind,
            };
            db.ReportVotes.Add(newVote);
            try
            {
                await db.SaveChangesAsync();
            }
            catch (DbUpdateException)
            {
                db.Entry(newVote).State = EntityState.Detached;
                vote = await db.ReportVotes.FirstAsync(v => v.ReportId == id && v.UserId == userId);
                vote.Vote = kind;
                await db.SaveChangesAsync();
            }
        }
        else
        {
            vote.Vote = kind;
            await db.SaveChangesAsync();
        }
        return Results.Ok(new { reportId = id, vote = kind.ToString() });
    }

    private static async Task<IResult> RemoveVote(Guid id, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = CurrentUserId(principal);
        if (userId is null)
            return Results.Unauthorized();

        var vote = await db.ReportVotes.FirstOrDefaultAsync(v => v.ReportId == id && v.UserId == userId);
        if (vote is null)
            return Results.NoContent();
        db.ReportVotes.Remove(vote);
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    private static async Task<IResult> GetMyVotes(ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = CurrentUserId(principal);
        if (userId is null)
            return Results.Unauthorized();

        var votes = await db.ReportVotes
            .Where(v => v.UserId == userId)
            .Select(v => new { v.ReportId, vote = v.Vote.ToString() })
            .ToListAsync();
        return Results.Ok(votes);
    }

    private static async Task<IResult> GetPublicReports(
        AppDbContext db, string? category, string? provider)
    {
        var query = db.Reports
            .Where(r => r.IsPublic && !r.HiddenByAdmin)
            .Include(r => r.Category)
            .Include(r => r.SeverityOption)
            .AsQueryable();
        if (category is not null)
            query = query.Where(r => r.Category.Key == category);
        if (provider is not null)
            query = query.Where(r => r.Provider == provider);

        var reports = await query.OrderByDescending(r => r.CreatedAt).Take(500).ToListAsync();
        var ids = reports.Select(r => r.Id).ToList();
        var counts = await db.ReportVotes
            .Where(v => ids.Contains(v.ReportId))
            .GroupBy(v => v.ReportId)
            .Select(g => new
            {
                ReportId = g.Key,
                Confirms = g.Count(v => v.Vote == VoteKind.CONFIRM),
                Denies = g.Count(v => v.Vote == VoteKind.DENY),
            })
            .ToDictionaryAsync(c => c.ReportId);

        return Results.Ok(reports.Select(r => new
        {
            r.Id,
            category = r.Category.Key,
            severity = r.SeverityOption != null ? r.SeverityOption.Key : null,
            confirms = counts.TryGetValue(r.Id, out var c) ? c.Confirms : 0,
            denies = counts.TryGetValue(r.Id, out var d) ? d.Denies : 0,
            lat = r.Geom.Y,
            lng = r.Geom.X,
            r.Description,
            r.Provider,
            status = r.Status.ToString(),
            r.CreatedAt,
            r.UpdatedAt,
        }));
    }

    private static async Task<IResult> GetMapPoints(AppDbContext db, string? category)
    {
        var query = db.Reports
            .Where(r => r.IsPublic && !r.HiddenByAdmin)
            .Join(db.Users, r => r.UserId, u => u.Id, (r, u) => new { r.Category.Key, r.Geom, u.Level });
        if (category is not null)
            query = query.Where(p => p.Key == category);
        var points = await query
            .Select(p => new { p.Key, p.Geom.Y, p.Geom.X, p.Level })
            .ToListAsync();

        return Results.Ok(points.Select(p => new
        {
            category = p.Key,
            lat = p.Y,
            lng = p.X,
            weight = TrustWeight(p.Level),
        }));
    }

    private static async Task<IResult> GetCategories(AppDbContext db)
    {
        var categories = await db.ReportCategories.OrderBy(c => c.Id).ToListAsync();
        var severities = await db.SeverityOptions
            .OrderBy(s => s.SortOrder).ThenBy(s => s.Id)
            .ToListAsync();
        var templates = await db.ReportTemplates
            .Include(t => t.SeverityOption)
            .OrderBy(t => t.SortOrder).ThenBy(t => t.Id)
            .ToListAsync();
        return Results.Ok(categories.Select(c => new
        {
            c.Key,
            names = System.Text.Json.JsonDocument.Parse(c.NameI18n).RootElement,
            severities = severities
                .Where(s => s.CategoryId == c.Id)
                .Select(s => new
                {
                    s.Key,
                    names = System.Text.Json.JsonDocument.Parse(s.NameI18n).RootElement,
                }),
            templates = templates
                .Where(t => t.CategoryId == c.Id)
                .Select(t => new
                {
                    t.Key,
                    title = System.Text.Json.JsonDocument.Parse(t.TitleI18n).RootElement,
                    description = System.Text.Json.JsonDocument.Parse(t.DescriptionI18n).RootElement,
                    severity = t.SeverityOption != null ? t.SeverityOption.Key : null,
                }),
        }));
    }

    public sealed class ZoneReportRow
    {
        public int ZoneId { get; set; }
        public string Category { get; set; } = "";
        public string Status { get; set; } = "";
        public int Level { get; set; }
    }

    private static async Task<IResult> GetMapZones(AppDbContext db)
    {
        var zones = await db.Zones.ToListAsync();
        var rows = await db.Database
            .SqlQuery<ZoneReportRow>($"""
                SELECT z.id AS "ZoneId", c.key AS "Category", r.status AS "Status", u.level AS "Level"
                FROM zones z
                JOIN reports r ON r.is_public AND NOT r.hidden_by_admin AND ST_Contains(z.geom, r.geom)
                JOIN users u ON u.id = r.user_id
                JOIN report_categories c ON c.id = r.category_id
                """)
            .ToListAsync();

        var byZone = rows.GroupBy(r => r.ZoneId).ToDictionary(g => g.Key, g => g.ToList());
        var geoJson = new System.Text.Json.JsonSerializerOptions();
        geoJson.Converters.Add(new NetTopologySuite.IO.Converters.GeoJsonConverterFactory());
        var result = zones.Select(z =>
        {
            var inside = byZone.TryGetValue(z.Id, out var l) ? l : [];
            var statuses = inside
                .Select(r => Enum.TryParse<ReportStatus>(r.Status, out var s) ? s : ReportStatus.SOCIAL)
                .ToList();
            return new
            {
                z.Id,
                z.Name,
                count = inside.Count,
                weightedCount = inside.Sum(r => TrustWeight(r.Level)),
                openCount = statuses.Count(s => s != ReportStatus.RESOLVED),
                resolvedCount = statuses.Count(s => s == ReportStatus.RESOLVED),
                urgency = inside.Zip(statuses).Sum(x => TrustWeight(x.First.Level) * StatusFactor(x.Second)),
                byCategory = inside
                    .GroupBy(r => r.Category)
                    .OrderByDescending(g => g.Count())
                    .ToDictionary(g => g.Key, g => g.Count()),
                geom = System.Text.Json.JsonSerializer.SerializeToElement(z.Geom, geoJson),
            };
        });
        return Results.Ok(result);
    }

    public sealed class ReportZoneRow
    {
        public int Id { get; set; }
        public int Count { get; set; }
        public double WeightedCount { get; set; }
        public double Urgency { get; set; }
        public string Geojson { get; set; } = "";
    }

    private static async Task<IResult> GetReportZones(AppDbContext db, string? category)
    {
        const double epsMeters = 300;
        const double bufferMeters = 40;

        var rows = await db.Database
            .SqlQuery<ReportZoneRow>($"""
                WITH clustered AS (
                  SELECT r.geom, u.level, r.status,
                         ST_ClusterDBSCAN(ST_Transform(r.geom, 3857), {epsMeters}, 2) OVER () AS cid
                  FROM reports r
                  JOIN users u ON u.id = r.user_id
                  JOIN report_categories c ON c.id = r.category_id
                  WHERE r.is_public AND NOT r.hidden_by_admin
                    AND ({category}::text IS NULL OR c.key = {category}::text)
                )
                SELECT cid AS "Id",
                       COUNT(*)::int AS "Count",
                       SUM(CASE WHEN level >= 3 THEN 2.0 WHEN level = 2 THEN 1.5 ELSE 1.0 END) AS "WeightedCount",
                       SUM((CASE WHEN level >= 3 THEN 2.0 WHEN level = 2 THEN 1.5 ELSE 1.0 END)
                         * (CASE status WHEN 'RESOLVED' THEN 0 WHEN 'AUTHORITY' THEN 1.5 ELSE 1 END)) AS "Urgency",
                       ST_AsGeoJSON(ST_Buffer(ST_ConvexHull(ST_Collect(geom))::geography, {bufferMeters})::geometry) AS "Geojson"
                FROM clustered
                WHERE cid IS NOT NULL
                GROUP BY cid
                """)
            .ToListAsync();

        return Results.Ok(rows.Select(r => new
        {
            r.Id,
            count = r.Count,
            weightedCount = r.WeightedCount,
            urgency = r.Urgency,
            geom = System.Text.Json.JsonDocument.Parse(r.Geojson).RootElement,
        }));
    }

    private static async Task<(Report? Report, IResult? Error)> LoadOwned(
        Guid id, ClaimsPrincipal principal, AppDbContext db)
    {
        var userId = CurrentUserId(principal);
        if (userId is null)
            return (null, Results.Unauthorized());
        var report = await db.Reports
            .Include(r => r.Category)
            .Include(r => r.SeverityOption)
            .FirstOrDefaultAsync(r => r.Id == id);
        if (report is null)
            return (null, Results.NotFound());
        if (report.UserId != userId)
            return (null, Results.Forbid());
        return (report, null);
    }

    private static object ToOwnedDto(Report r) => new
    {
        r.Id,
        category = r.Category.Key,
        severity = r.SeverityOption != null ? r.SeverityOption.Key : null,
        lat = r.Geom.Y,
        lng = r.Geom.X,
        r.Description,
        r.Provider,
        status = r.Status.ToString(),
        r.AuthorityFolio,
        r.IsPublic,
        r.HiddenByAdmin,
        r.CreatedAt,
        r.UpdatedAt,
    };

    public sealed record CreateReportRequest(string CategoryKey, double Lat, double Lng, string Description, string? Provider, string? SeverityKey);
    public sealed record PromoteRequest(string? AuthorityFolio);
    public sealed record VisibilityRequest(bool IsPublic);
    public sealed record PresignRequest(string ContentType, string Kind);
    public sealed record RegisterEvidenceRequest(string Key, string Kind, string ContentType);
    public sealed record VoteRequest(string Vote);
}
