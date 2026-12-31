using System.Security.Claims;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CommunityMonitor.Api.Admin;

public static partial class AdminEndpoints
{
    public static void MapAdminEndpoints(this IEndpointRouteBuilder routes)
    {
        var admin = routes.MapGroup("/api/admin").RequireAuthorization("admin");

        admin.MapGet("/stats", GetStats);
        admin.MapGet("/reports", ListReports);
        admin.MapGet("/users", ListUsers);
        admin.MapGet("/moderation-actions", ListActions);
        admin.MapPost("/reports/{id:guid}/visibility", SetHidden);
        admin.MapPost("/reports/{id:guid}/status", OverrideStatus);
        admin.MapPost("/users/{id:guid}/suspend", SetSuspended);
        admin.MapGet("/severities", ListSeverities);
        admin.MapPost("/severities", CreateSeverity);
        admin.MapPut("/severities/{id:int}", UpdateSeverity);
        admin.MapDelete("/severities/{id:int}", DeleteSeverity);
    }

    private static Guid? AdminId(ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        return Guid.TryParse(sub, out var id) ? id : null;
    }

    private static async Task<IResult> GetStats(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        var weekAgo = now.AddDays(-7);
        var dayAgo = now.AddDays(-1);

        var statusCounts = await db.Reports
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();
        var byStatus = statusCounts.ToDictionary(x => x.Status.ToString(), x => x.Count);

        return Results.Ok(new
        {
            reports = new
            {
                total = statusCounts.Sum(x => x.Count),
                last24h = await db.Reports.CountAsync(r => r.CreatedAt >= dayAgo),
                last7d = await db.Reports.CountAsync(r => r.CreatedAt >= weekAgo),
                hidden = await db.Reports.CountAsync(r => r.HiddenByAdmin),
                byStatus,
            },
            users = new
            {
                total = await db.Users.CountAsync(),
                suspended = await db.Users.CountAsync(u => u.SuspendedAt != null),
                last7d = await db.Users.CountAsync(u => u.CreatedAt >= weekAgo),
            },
            actions = new
            {
                total = await db.ModerationActions.CountAsync(),
                last7d = await db.ModerationActions.CountAsync(a => a.CreatedAt >= weekAgo),
            },
        });
    }

    private static async Task<IResult> ListReports(
        AppDbContext db, string? status, string? category, string? visibility)
    {
        var query = db.Reports
            .Include(r => r.Category)
            .Include(r => r.SeverityOption)
            .Include(r => r.User)
            .AsQueryable();
        if (Enum.TryParse<ReportStatus>(status, true, out var s) && Enum.IsDefined(s))
            query = query.Where(r => r.Status == s);
        if (category is not null)
            query = query.Where(r => r.Category.Key == category);
        query = visibility switch
        {
            "public" => query.Where(r => r.IsPublic && !r.HiddenByAdmin),
            "private" => query.Where(r => !r.IsPublic),
            "hidden" => query.Where(r => r.HiddenByAdmin),
            _ => query,
        };

        var reports = await query.OrderByDescending(r => r.CreatedAt).Take(200).ToListAsync();
        return Results.Ok(reports.Select(r => new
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
            author = new { r.User.Id, r.User.Alias, r.User.Level },
        }));
    }

    private static async Task<IResult> ListUsers(AppDbContext db, string? q)
    {
        var query = db.Users.AsQueryable();
        if (q is not null)
            query = query.Where(u => u.Alias.Contains(q));

        var users = await query.OrderByDescending(u => u.CreatedAt).Take(100).ToListAsync();
        return Results.Ok(users.Select(u => new
        {
            u.Id,
            u.Alias,
            email = MaskEmail(u.Email),
            u.Level,
            role = u.Role.ToString(),
            suspended = u.SuspendedAt != null,
            u.CreatedAt,
        }));
    }

    private static string? MaskEmail(string? email)
    {
        if (email is null) return null;
        var at = email.IndexOf('@');
        if (at <= 0)
            return "***";
        return at == 1 ? $"*{email[at..]}" : $"{email[0]}***{email[at..]}";
    }

    private static async Task<IResult> ListActions(AppDbContext db)
    {
        var actions = await db.ModerationActions
            .OrderByDescending(a => a.CreatedAt).Take(200).ToListAsync();
        return Results.Ok(actions.Select(a => new
        {
            a.Id,
            targetType = a.TargetType.ToString(),
            a.TargetId,
            a.Action,
            a.AdminId,
            a.Reason,
            a.CreatedAt,
        }));
    }

    private static bool ReasonTooLong(string? reason) => reason is { Length: > 500 };

    private static async Task<IResult> SetHidden(
        Guid id, HideRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        if (request.Hidden is null || ReasonTooLong(request.Reason))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["request"] = ["hidden is required; reason max 500 chars"] });

        var report = await db.Reports.FindAsync(id);
        if (report is null)
            return Results.NotFound();
        if (report.HiddenByAdmin == request.Hidden.Value)
            return Results.Ok(new { report.Id, report.HiddenByAdmin });

        report.HiddenByAdmin = request.Hidden.Value;
        report.UpdatedAt = DateTimeOffset.UtcNow;
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.Report,
            TargetId = id,
            Action = request.Hidden.Value ? "HIDE" : "UNHIDE",
            AdminId = adminId.Value,
            Reason = request.Reason,
        });
        await db.SaveChangesAsync();
        return Results.Ok(new { report.Id, report.HiddenByAdmin });
    }

    private static async Task<IResult> OverrideStatus(
        Guid id, StatusRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        if (!Enum.TryParse<ReportStatus>(request.Status, true, out var to) || !Enum.IsDefined(to)
            || ReasonTooLong(request.Reason))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["status"] = ["SOCIAL|AUTHORITY|RESOLVED"] });
        if (to == ReportStatus.AUTHORITY && string.IsNullOrWhiteSpace(request.AuthorityFolio))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["authorityFolio"] = ["Folio required for AUTHORITY status"] });
        if (request.AuthorityFolio is { Length: > 64 })
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["authorityFolio"] = ["Folio max 64 chars"] });

        var report = await db.Reports.FindAsync(id);
        if (report is null)
            return Results.NotFound();
        if (report.Status == to)
            return Results.Ok(new { report.Id, status = report.Status.ToString() });

        db.ReportStatusHistory.Add(new ReportStatusHistory
        {
            Id = Guid.NewGuid(),
            ReportId = id,
            FromStatus = report.Status,
            ToStatus = to,
            ActorUserId = adminId.Value,
        });
        report.Status = to;
        if (request.AuthorityFolio is not null)
            report.AuthorityFolio = request.AuthorityFolio.Trim();
        report.UpdatedAt = DateTimeOffset.UtcNow;
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.Report,
            TargetId = id,
            Action = "STATUS_OVERRIDE",
            AdminId = adminId.Value,
            Reason = request.Reason,
        });
        await db.SaveChangesAsync();
        return Results.Ok(new { report.Id, status = report.Status.ToString() });
    }

    private static async Task<IResult> SetSuspended(
        Guid id, SuspendRequest request, ClaimsPrincipal principal, AppDbContext db,
        CommunityMonitor.Api.Auth.RefreshTokenService refreshTokens,
        Microsoft.Extensions.Caching.Memory.IMemoryCache cache)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        if (request.Suspended is null || ReasonTooLong(request.Reason))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["request"] = ["suspended is required; reason max 500 chars"] });

        var user = await db.Users.FindAsync(id);
        if (user is null)
            return Results.NotFound();

        if (user.Role == UserRole.Admin)
            return Results.Conflict(new { error = "cannot_suspend_admin" });
        if ((user.SuspendedAt is not null) == request.Suspended.Value)
            return Results.Ok(new { user.Id, suspended = user.SuspendedAt != null });

        user.SuspendedAt = request.Suspended.Value ? DateTimeOffset.UtcNow : null;
        if (request.Suspended.Value)
            await refreshTokens.RevokeAllForUserAsync(id);
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.User,
            TargetId = id,
            Action = request.Suspended.Value ? "SUSPEND" : "REACTIVATE",
            AdminId = adminId.Value,
            Reason = request.Reason,
        });
        await db.SaveChangesAsync();
        cache.Remove($"susp:{id}");
        return Results.Ok(new { user.Id, suspended = user.SuspendedAt != null });
    }

    private static async Task<IResult> ListSeverities(AppDbContext db)
    {
        var options = await db.SeverityOptions
            .Include(s => s.Category)
            .OrderBy(s => s.CategoryId).ThenBy(s => s.SortOrder).ThenBy(s => s.Id)
            .ToListAsync();
        return Results.Ok(options.Select(s => new
        {
            s.Id,
            category = s.Category.Key,
            s.Key,
            names = System.Text.Json.JsonDocument.Parse(s.NameI18n).RootElement,
            s.SortOrder,
        }));
    }

    [System.Text.RegularExpressions.GeneratedRegex("^[a-z0-9_-]{1,32}$", System.Text.RegularExpressions.RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex SeverityKeyRegex();

    private static bool ValidSeverityKey(string? key) =>
        key is not null && SeverityKeyRegex().IsMatch(key);

    private static IResult? ValidateSeverityRequest(SeverityRequest request, out Dictionary<string, string[]> errors)
    {
        errors = new Dictionary<string, string[]>();
        if (!ValidSeverityKey(request.Key))
            errors["key"] = ["Key required: lowercase slug, max 32 chars"];
        if (string.IsNullOrWhiteSpace(request.NameEs) || request.NameEs.Length > 64)
            errors["nameEs"] = ["Spanish name required, max 64 chars"];
        if (string.IsNullOrWhiteSpace(request.NameEn) || request.NameEn.Length > 64)
            errors["nameEn"] = ["English name required, max 64 chars"];
        if (request.SortOrder is < 0 or > 999)
            errors["sortOrder"] = ["Sort order must be 0-999"];
        return errors.Count > 0 ? Results.ValidationProblem(errors) : null;
    }

    private static string SeverityNames(string es, string en) =>
        System.Text.Json.JsonSerializer.Serialize(new { es = es.Trim(), en = en.Trim() });

    private static async Task<IResult> CreateSeverity(
        SeverityRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        if (ValidateSeverityRequest(request, out _) is { } invalid)
            return invalid;
        var category = await db.ReportCategories.FirstOrDefaultAsync(c => c.Key == request.CategoryKey);
        if (category is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["categoryKey"] = ["Unknown category"] });
        var exists = await db.SeverityOptions.AnyAsync(s => s.CategoryId == category.Id && s.Key == request.Key);
        if (exists)
            return Results.Conflict(new { error = "severity_key_exists" });

        var option = new SeverityOption
        {
            CategoryId = category.Id,
            Key = request.Key!,
            NameI18n = SeverityNames(request.NameEs!, request.NameEn!),
            SortOrder = request.SortOrder ?? 0,
        };
        db.SeverityOptions.Add(option);
        await db.SaveChangesAsync();
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.SeverityOption,
            TargetId = Guid.Empty,
            Action = "SEVERITY_CREATE",
            AdminId = adminId.Value,
            Reason = $"{option.Id}:{category.Key}:{option.Key}",
        });
        await db.SaveChangesAsync();
        return Results.Created($"/api/admin/severities/{option.Id}", new
        {
            option.Id,
            category = category.Key,
            option.Key,
            names = System.Text.Json.JsonDocument.Parse(option.NameI18n).RootElement,
            option.SortOrder,
        });
    }

    private static async Task<IResult> UpdateSeverity(
        int id, SeverityRequest request, ClaimsPrincipal principal, AppDbContext db)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        if (ValidateSeverityRequest(request, out _) is { } invalid)
            return invalid;
        var option = await db.SeverityOptions.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == id);
        if (option is null)
            return Results.NotFound();
        var category = await db.ReportCategories.FirstOrDefaultAsync(c => c.Key == request.CategoryKey);
        if (category is null)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["categoryKey"] = ["Unknown category"] });
        var clash = await db.SeverityOptions
            .AnyAsync(s => s.Id != id && s.CategoryId == category.Id && s.Key == request.Key);
        if (clash)
            return Results.Conflict(new { error = "severity_key_exists" });

        option.CategoryId = category.Id;
        option.Key = request.Key!;
        option.NameI18n = SeverityNames(request.NameEs!, request.NameEn!);
        option.SortOrder = request.SortOrder ?? 0;
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.SeverityOption,
            TargetId = Guid.Empty,
            Action = "SEVERITY_UPDATE",
            AdminId = adminId.Value,
            Reason = $"{option.Id}:{category.Key}:{option.Key}",
        });
        await db.SaveChangesAsync();
        return Results.Ok(new
        {
            option.Id,
            category = category.Key,
            option.Key,
            names = System.Text.Json.JsonDocument.Parse(option.NameI18n).RootElement,
            option.SortOrder,
        });
    }

    private static async Task<IResult> DeleteSeverity(
        int id, ClaimsPrincipal principal, AppDbContext db)
    {
        var adminId = AdminId(principal);
        if (adminId is null)
            return Results.Unauthorized();
        var option = await db.SeverityOptions.Include(s => s.Category).FirstOrDefaultAsync(s => s.Id == id);
        if (option is null)
            return Results.NotFound();
        var inUse = await db.Reports.AnyAsync(r => r.SeverityOptionId == id)
            || await db.ReportTemplates.AnyAsync(t => t.SeverityOptionId == id);
        if (inUse)
            return Results.Conflict(new { error = "severity_in_use" });

        db.SeverityOptions.Remove(option);
        db.ModerationActions.Add(new ModerationAction
        {
            Id = Guid.NewGuid(),
            TargetType = ModerationTarget.SeverityOption,
            TargetId = Guid.Empty,
            Action = "SEVERITY_DELETE",
            AdminId = adminId.Value,
            Reason = $"{option.Id}:{option.Category.Key}:{option.Key}",
        });
        await db.SaveChangesAsync();
        return Results.NoContent();
    }

    public sealed record HideRequest(bool? Hidden, string? Reason);
    public sealed record StatusRequest(string Status, string? AuthorityFolio, string? Reason);
    public sealed record SuspendRequest(bool? Suspended, string? Reason);
    public sealed record SeverityRequest(string? CategoryKey, string? Key, string? NameEs, string? NameEn, int? SortOrder);
}
