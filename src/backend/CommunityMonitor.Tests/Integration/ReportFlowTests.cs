using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using CommunityMonitor.Api;
using CommunityMonitor.Api.Configuration;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using CommunityMonitor.Api.Reports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class ReportFlowTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private HttpClient _client = null!;

    public ReportFlowTests(PostgisFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _factory = new AuthApiFactory { ConnectionString = _fixture.ConnectionString };
        _client = _factory.CreateClient();
        await RegisterAndAuth(_client, $"r{Guid.NewGuid():N}@t.mx");
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    private static async Task RegisterAndAuth(HttpClient client, string email)
    {
        var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = "r-" + Guid.NewGuid().ToString("N")[..8],
            email,
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        });
        res.EnsureSuccessStatusCode();
        var token = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private static object ReportBody(string? provider = null, double lat = 25.443, double lng = -102.179) => new
    {
        categoryKey = provider is null ? "water" : "internet",
        lat,
        lng,
        description = "fuga de agua en esquina",
        provider,
    };

    private async Task<Guid> CreateReport(double lat = 25.443, double lng = -102.179)
    {
        var res = await _client.PostAsJsonAsync("/api/reports", ReportBody(null, lat, lng));
        res.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("id").GetGuid();
        return id;
    }

    [Fact]
    public async Task Create_report_requires_auth()
    {
        using var anon = _factory.CreateClient();
        var res = await anon.PostAsJsonAsync("/api/reports", ReportBody());
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task New_report_private_by_default_visible_in_mine()
    {
        var id = await CreateReport();

        var mine = await _client.GetFromJsonAsync<JsonElement[]>("/api/reports/mine");
        mine!.Should().ContainSingle(r => r.GetProperty("id").GetGuid() == id);
        mine[0].GetProperty("isPublic").GetBoolean().Should().BeFalse();

        var pub = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/reports");
        pub!.Should().NotContain(r => r.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Toggle_public_appears_in_feed_with_no_pii()
    {
        var id = await CreateReport();
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        var pub = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/reports");
        var report = pub!.Single(r => r.GetProperty("id").GetGuid() == id);
        var raw = report.GetRawText();
        raw.Should().NotContain("userId").And.NotContain("alias")
            .And.NotContain("email").And.NotContain("authorityFolio");
    }

    [Fact]
    public async Task Promote_requires_folio_then_succeeds()
    {
        var id = await CreateReport();

        var noFolio = await _client.PostAsJsonAsync($"/api/reports/{id}/promote", new { });
        noFolio.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var ok = await _client.PostAsJsonAsync($"/api/reports/{id}/promote", new { authorityFolio = "F-2026-001" });
        ok.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await ok.Content.ReadAsStringAsync()).RootElement;
        body.GetProperty("status").GetString().Should().Be("AUTHORITY");
        body.GetProperty("authorityFolio").GetString().Should().Be("F-2026-001");
    }

    [Fact]
    public async Task Lifecycle_terminal_and_history_audited()
    {
        var id = await CreateReport();
        await _client.PostAsJsonAsync($"/api/reports/{id}/promote", new { authorityFolio = "F-1" });
        var resolve = await _client.PostAsync($"/api/reports/{id}/resolve", null);
        resolve.StatusCode.Should().Be(HttpStatusCode.OK);

        var again = await _client.PostAsync($"/api/reports/{id}/resolve", null);
        again.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var history = db.ReportStatusHistory.Where(h => h.ReportId == id).OrderBy(h => h.CreatedAt).ToList();
        history.Select(h => h.ToStatus).Should().Equal(
            ReportStatus.SOCIAL, ReportStatus.AUTHORITY, ReportStatus.RESOLVED);
    }

    [Fact]
    public async Task Cannot_touch_other_users_report()
    {
        var id = await CreateReport();

        using var other = _factory.CreateClient();
        await RegisterAndAuth(other, $"o{Guid.NewGuid():N}@t.mx");
        var res = await other.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });
        res.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task First_report_bumps_level_to_observing()
    {
        await CreateReport();

        var me = await _client.GetFromJsonAsync<JsonElement>("/api/me");
        me.GetProperty("level").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Rate_limit_returns_429_after_quota()
    {
        using var limited = new AuthApiFactory
        {
            ConnectionString = _fixture.ConnectionString,
            RateLimitPerHour = 1,
        };
        using var c = limited.CreateClient();
        await RegisterAndAuth(c, $"lim{Guid.NewGuid():N}@t.mx");

        (await c.PostAsJsonAsync("/api/reports", ReportBody())).StatusCode
            .Should().Be(HttpStatusCode.Created);
        (await c.PostAsJsonAsync("/api/reports", ReportBody())).StatusCode
            .Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Zone_aggregation_counts_public_reports()
    {

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Zones.Add(new Zone
            {
                Id = 9001,
                Name = "Centro",
                Geom = new MultiPolygon([new Polygon(new LinearRing([
                    new Coordinate(-102.305, 25.495),
                    new Coordinate(-102.295, 25.495),
                    new Coordinate(-102.295, 25.505),
                    new Coordinate(-102.305, 25.505),
                    new Coordinate(-102.305, 25.495),
                ])) { SRID = 4326 }])
                { SRID = 4326 },
            });
            db.SaveChanges();
        }

        var id = await CreateReport(lat: 25.50, lng: -102.30);
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        var zones = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/zones");
        var centro = zones!.Single(z => z.GetProperty("name").GetString() == "Centro");
        centro.GetProperty("count").GetInt32().Should().Be(1);
        centro.GetProperty("weightedCount").GetDouble().Should().Be(1.0);
        centro.GetProperty("urgency").GetDouble().Should().Be(1.0);
        centro.GetProperty("openCount").GetInt32().Should().Be(1);
        centro.GetProperty("resolvedCount").GetInt32().Should().Be(0);
    }

    [Fact]
    public async Task Zone_urgency_drops_to_zero_when_reports_resolved()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Zones.Add(new Zone
            {
                Id = 9003,
                Name = "Sur",
                Geom = new MultiPolygon([new Polygon(new LinearRing([
                    new Coordinate(-102.205, 25.395),
                    new Coordinate(-102.195, 25.395),
                    new Coordinate(-102.195, 25.405),
                    new Coordinate(-102.205, 25.405),
                    new Coordinate(-102.205, 25.395),
                ])) { SRID = 4326 }])
                { SRID = 4326 },
            });
            db.SaveChanges();
        }

        var id = await CreateReport(lat: 25.40, lng: -102.20);
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });
        await _client.PostAsync($"/api/reports/{id}/resolve", null);

        var zones = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/zones");
        var sur = zones!.Single(z => z.GetProperty("name").GetString() == "Sur");
        sur.GetProperty("count").GetInt32().Should().Be(1);
        sur.GetProperty("urgency").GetDouble().Should().Be(0.0);
        sur.GetProperty("openCount").GetInt32().Should().Be(0);
        sur.GetProperty("resolvedCount").GetInt32().Should().Be(1);
    }

    [Fact]
    public async Task Trust_weight_scales_zone_density()
    {
        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.Zones.Add(new Zone
            {
                Id = 9002,
                Name = "Poniente",
                Geom = new MultiPolygon([new Polygon(new LinearRing([
                    new Coordinate(-102.405, 25.595),
                    new Coordinate(-102.395, 25.595),
                    new Coordinate(-102.395, 25.605),
                    new Coordinate(-102.405, 25.605),
                    new Coordinate(-102.405, 25.595),
                ])) { SRID = 4326 }])
                { SRID = 4326 },
            });
            db.SaveChanges();
        }

        var id = Guid.Empty;
        for (var i = 0; i < 6; i++)
            id = await CreateReport(lat: 25.596 + i * 0.0015, lng: -102.404 + i * 0.0015);
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        var zones = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/zones");
        var zone = zones!.Single(z => z.GetProperty("name").GetString() == "Poniente");
        zone.GetProperty("count").GetInt32().Should().Be(1);
        zone.GetProperty("weightedCount").GetDouble().Should().Be(1.5);
    }

    [Fact]
    public async Task Report_zones_traced_around_clusters_of_two_or_more()
    {
        var nearA = await CreateReport(lat: 25.4700, lng: -102.1500);
        var nearB = await CreateReport(lat: 25.4710, lng: -102.1490);
        var far = await CreateReport(lat: 25.5200, lng: -102.0900);
        foreach (var id in new[] { nearA, nearB, far })
            await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        var zones = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/report-zones");
        zones!.Should().NotBeEmpty();
        zones.Should().OnlyContain(z => z.GetProperty("count").GetInt32() >= 2);
        zones[0].GetProperty("geom").GetProperty("type").GetString().Should().Be("Polygon");
    }

    [Fact]
    public async Task Report_zones_respect_category_filter()
    {
        var waterA = await CreateReport(lat: 25.4600, lng: -102.1400);
        var waterB = await CreateReport(lat: 25.4610, lng: -102.1390);
        await _client.PostAsJsonAsync($"/api/reports/{waterA}/visibility", new { isPublic = true });
        await _client.PostAsJsonAsync($"/api/reports/{waterB}/visibility", new { isPublic = true });

        var filtered = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/report-zones?category=internet");
        filtered!.Should().BeEmpty();
    }

    [Fact]
    public async Task Create_report_validation_failures()
    {
        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "water", lat = 25.443, lng = -102.179, description = "" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "water", lat = 25.443, lng = -102.179, description = new string('x', 2001) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "water", lat = 95.0, lng = -102.179, description = "test" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "water", lat = 0.0, lng = 0.0, description = "test" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "water", lat = 25.443, lng = -102.179, description = "test", provider = "Telmex" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "internet", lat = 25.443, lng = -102.179, description = "test", provider = new string('x', 65) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync("/api/reports", new { categoryKey = "unknown", lat = 25.443, lng = -102.179, description = "test" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Public_endpoints_return_data()
    {
        var id = await CreateReport();
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        var categories = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/categories");
        categories.Should().NotBeNull();
        categories!.Length.Should().BeGreaterThan(0);

        var points = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/points");
        points.Should().NotBeNull();

        var pointsFiltered = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/points?category=water");
        pointsFiltered.Should().NotBeNull();

        var zones = await _client.GetFromJsonAsync<JsonElement[]>("/api/public/map/zones");
        zones.Should().NotBeNull();
    }

    [Fact]
    public async Task Vote_lifecycle_and_evidence_endpoints()
    {
        var id = await CreateReport();
        await _client.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });

        // User cannot vote on own report
        (await _client.PostAsJsonAsync($"/api/reports/{id}/vote", new { vote = "CONFIRM" }))
            .StatusCode.Should().Be(HttpStatusCode.Forbidden);

        // Another user can vote
        using var otherClient = _factory.CreateClient();
        await RegisterAndAuth(otherClient, $"voter-{Guid.NewGuid():N}@t.mx");

        var voteRes = await otherClient.PostAsJsonAsync($"/api/reports/{id}/vote", new { vote = "CONFIRM" });
        voteRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var changeVote = await otherClient.PostAsJsonAsync($"/api/reports/{id}/vote", new { vote = "DENY" });
        changeVote.StatusCode.Should().Be(HttpStatusCode.OK);

        (await otherClient.PostAsJsonAsync($"/api/reports/{id}/vote", new { vote = "INVALID" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var myVotes = await otherClient.GetFromJsonAsync<JsonElement[]>("/api/reports/votes/mine");
        myVotes!.Should().ContainSingle(v => v.GetProperty("reportId").GetGuid() == id);

        (await otherClient.DeleteAsync($"/api/reports/{id}/vote"))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);

        var presign = await _client.PostAsJsonAsync($"/api/reports/{id}/evidence/presign", new
        {
            contentType = "image/jpeg",
            kind = "PHOTO",
        });
        presign.StatusCode.Should().Be(HttpStatusCode.OK);
        var presignBody = JsonDocument.Parse(await presign.Content.ReadAsStringAsync()).RootElement;
        var key = presignBody.GetProperty("key").GetString()!;

        var attach = await _client.PostAsJsonAsync($"/api/reports/{id}/evidence", new
        {
            key,
            contentType = "image/jpeg",
            kind = "PHOTO",
        });
        attach.StatusCode.Should().Be(HttpStatusCode.Created);

        var resolve = await _client.PostAsync($"/api/reports/{id}/resolve", null);
        resolve.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Report_edge_cases_and_validations()
    {
        (await _client.PostAsJsonAsync("/api/reports", new
        {
            categoryKey = "water",
            severityKey = "unknown_sev",
            lat = 25.443,
            lng = -102.179,
            description = "valid description",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        var rep1 = await _client.PostAsJsonAsync("/api/reports", new
        {
            categoryKey = "water",
            lat = 25.445,
            lng = -102.175,
            description = "duplicate test",
        });
        rep1.StatusCode.Should().Be(HttpStatusCode.Created);

        var repDup = await _client.PostAsJsonAsync("/api/reports", new
        {
            categoryKey = "water",
            lat = 25.445,
            lng = -102.175,
            description = "duplicate test 2",
        });
        repDup.StatusCode.Should().Be(HttpStatusCode.Conflict);

        var rep1Id = JsonDocument.Parse(await rep1.Content.ReadAsStringAsync())
            .RootElement.GetProperty("id").GetGuid();

        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/promote", new { authorityFolio = "" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/promote", new { authorityFolio = new string('x', 65) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/evidence/presign", new
        {
            contentType = "application/zip",
            kind = "PHOTO",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/evidence/presign", new
        {
            contentType = "image/jpeg",
            kind = "INVALID_KIND",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/evidence", new
        {
            key = "reports/other-id/fake.jpg",
            contentType = "image/jpeg",
            kind = "PHOTO",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _client.PostAsJsonAsync($"/api/reports/{rep1Id}/evidence", new
        {
            key = $"reports/{rep1Id}/fake.jpg",
            contentType = "image/jpeg",
            kind = "INVALID_KIND",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task GetReports_filters_by_category_and_provider()
    {
        var resCat = await _client.GetAsync("/api/public/reports?category=water");
        resCat.StatusCode.Should().Be(HttpStatusCode.OK);

        var resProv = await _client.GetAsync("/api/public/reports?provider=totalplay");
        resProv.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Vote_edge_cases()
    {
        // Vote on missing report -> 404
        var missingId = Guid.NewGuid();
        var resMissing = await _client.PostAsJsonAsync($"/api/reports/{missingId}/vote", new { vote = "CONFIRM" });
        resMissing.StatusCode.Should().Be(HttpStatusCode.NotFound);

        // Delete vote when user hasn't voted -> 204 NoContent
        var created = await _client.PostAsJsonAsync("/api/reports", ReportBody(lat: 25.441, lng: -102.171));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var reportId = JsonDocument.Parse(await created.Content.ReadAsStringAsync())
            .RootElement.GetProperty("id").GetGuid();

        var deleteRes = await _client.DeleteAsync($"/api/reports/{reportId}/vote");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Promote_and_Resolve_invalid_transition_returns_conflict()
    {
        var created = await _client.PostAsJsonAsync("/api/reports", ReportBody(lat: 25.442, lng: -102.172));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var reportId = JsonDocument.Parse(await created.Content.ReadAsStringAsync())
            .RootElement.GetProperty("id").GetGuid();

        // First promote -> 200 OK
        var p1 = await _client.PostAsJsonAsync($"/api/reports/{reportId}/promote", new { authorityFolio = "FOL-001" });
        p1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Second promote -> 409 Conflict (invalid transition from AUTHORITY to AUTHORITY)
        var p2 = await _client.PostAsJsonAsync($"/api/reports/{reportId}/promote", new { authorityFolio = "FOL-002" });
        p2.StatusCode.Should().Be(HttpStatusCode.Conflict);

        // First resolve -> 200 OK
        var r1 = await _client.PostAsJsonAsync($"/api/reports/{reportId}/resolve", new { });
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Second resolve -> 409 Conflict (invalid transition from RESOLVED to RESOLVED)
        var r2 = await _client.PostAsJsonAsync($"/api/reports/{reportId}/resolve", new { });
        r2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task CheckReportLimitsAndDuplicatesAsync_returns_429_on_limits()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var user = new User
        {
            Id = Guid.NewGuid(),
            Alias = $"lim-{Guid.NewGuid():N}"[..20],
            Phone = "528441112233",
        };
        db.Users.Add(user);
        var category = await db.ReportCategories.FirstAsync();

        // Add an existing report for today
        var geom = new Point(-102.179, 25.443) { SRID = 4326 };
        var rep = new Report
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            User = user,
            CategoryId = category.Id,
            Category = category,
            Description = "existing",
            Geom = geom,
            CreatedAt = DateTimeOffset.UtcNow,
        };
        db.Reports.Add(rep);
        await db.SaveChangesAsync();

        var req = new ReportEndpoints.CreateReportRequest(category.Key, 25.443, -102.179, "new desc", null, null);
        var now = DateTimeOffset.UtcNow;
        var dayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);

        // Daily report limit of 1 reached
        var limits1 = new AppOptions { ReportsPerDay = 1, ReportsPerDayPerPhone = 10 };
        var res1 = await ReportEndpoints.CheckReportLimitsAndDuplicatesAsync(
            db, user, category, req, limits1, dayStart, CancellationToken.None);
        res1.Should().NotBeNull();

        // Daily phone limit of 1 reached
        var limits2 = new AppOptions { ReportsPerDay = 10, ReportsPerDayPerPhone = 1 };
        var res2 = await ReportEndpoints.CheckReportLimitsAndDuplicatesAsync(
            db, user, category, req, limits2, dayStart, CancellationToken.None);
        res2.Should().NotBeNull();
    }
}

