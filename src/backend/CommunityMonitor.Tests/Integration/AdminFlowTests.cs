using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class AdminFlowTests : IAsyncLifetime
{
    private const string AdminEmail = "admin@t.mx";
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private HttpClient _admin = null!;
    private HttpClient _user = null!;

    public AdminFlowTests(PostgisFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _factory = new AuthApiFactory
        {
            ConnectionString = _fixture.ConnectionString,
            AdminEmail = AdminEmail,
        };
        _admin = _factory.CreateClient();
        _user = _factory.CreateClient();
        await Register(_admin, AdminEmail, "admin-user");
        await Register(_user, $"u{Guid.NewGuid():N}@t.mx", "plain-user");

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        db.Users.Single(u => u.Email == AdminEmail).Role = UserRole.Admin;
        await db.SaveChangesAsync();

        _admin.DefaultRequestHeaders.Authorization = null;
        var res = await _admin.PostAsJsonAsync("/api/auth/login",
            new { identifier = AdminEmail, password = "s3cure-pass" });
        res.EnsureSuccessStatusCode();
        var token = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString();
        _admin.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    public async Task DisposeAsync()
    {
        _admin.Dispose();
        _user.Dispose();
        await _factory.DisposeAsync();
    }

    private static async Task Register(HttpClient client, string email, string alias)
    {
        var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = $"{alias}-{Guid.NewGuid():N}"[..28],
            email,
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        });
        if (res.StatusCode == HttpStatusCode.Conflict)
        {

            res = await client.PostAsJsonAsync("/api/auth/login", new { identifier = email, password = "s3cure-pass" });
        }
        res.EnsureSuccessStatusCode();
        var token = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<Guid> CreatePublicReport()
    {
        var res = await _user.PostAsJsonAsync("/api/reports", new
        {
            categoryKey = "water",
            lat = 25.7,
            lng = -102.5,
            description = "admin test report",
        });
        var id = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("id").GetGuid();
        await _user.PostAsJsonAsync($"/api/reports/{id}/visibility", new { isPublic = true });
        return id;
    }

    [Fact]
    public async Task Register_with_admin_email_does_not_grant_role()
    {
        var me = await _admin.GetFromJsonAsync<JsonElement>("/api/me");

        using var client = _factory.CreateClient();
        var email = $"other@t.mx";
        _factory.AdminEmail = $"{AdminEmail},{email}";
        var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = $"privesc-{Guid.NewGuid():N}"[..28],
            email,
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        });
        res.EnsureSuccessStatusCode();
        var role = JsonDocument.Parse(await res.Content.ReadAsStringAsync())
            .RootElement.GetProperty("user").GetProperty("role").GetString();
        role.Should().Be("User");
    }

    [Fact]
    public async Task Non_admin_gets_403_on_admin_endpoints()
    {
        (await _user.GetAsync("/api/admin/reports")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await _user.GetAsync("/api/admin/users")).StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var anon = _factory.CreateClient();
        (await anon.GetAsync("/api/admin/reports")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Admin_sees_queue_with_owner_alias_and_folio()
    {
        var id = await CreatePublicReport();
        await _user.PostAsJsonAsync($"/api/reports/{id}/promote", new { authorityFolio = "F-99" });

        var reports = await _admin.GetFromJsonAsync<JsonElement[]>("/api/admin/reports");
        var report = reports!.Single(r => r.GetProperty("id").GetGuid() == id);
        report.GetProperty("authorityFolio").GetString().Should().Be("F-99");
        report.GetProperty("author").GetProperty("alias").GetString().Should().StartWith("plain-user");
    }

    [Fact]
    public async Task Hidden_report_excluded_from_public_feed()
    {
        var id = await CreatePublicReport();
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        var pub = await _user.GetFromJsonAsync<JsonElement[]>("/api/public/reports");
        pub!.Should().NotContain(r => r.GetProperty("id").GetGuid() == id);

        await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = false });
        pub = await _user.GetFromJsonAsync<JsonElement[]>("/api/public/reports");
        pub!.Should().Contain(r => r.GetProperty("id").GetGuid() == id);
    }

    [Fact]
    public async Task Suspended_user_blocked_from_api()
    {
        await CreatePublicReport();
        var meBody = await (await _user.GetAsync("/api/me")).Content.ReadAsStringAsync();
        var alias = JsonDocument.Parse(meBody).RootElement.GetProperty("alias").GetString()!;

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var uid = db.Users.Single(u => u.Alias == alias).Id;

        (await _admin.PostAsJsonAsync($"/api/admin/users/{uid}/suspend", new { suspended = true }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await _user.GetAsync("/api/me")).StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Admin_status_override_audited()
    {
        var id = await CreatePublicReport();
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/status", new { status = "RESOLVED" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var report = db.Reports.Find(id)!;
        report.Status.Should().Be(ReportStatus.RESOLVED);
        db.ReportStatusHistory.Where(h => h.ReportId == id)
            .Should().Contain(h => h.ToStatus == ReportStatus.RESOLVED);
        db.ModerationActions
            .Should().Contain(a => a.TargetId == id && a.Action == "STATUS_OVERRIDE");
    }

    [Fact]
    public async Task Admin_cannot_suspend_admin_or_send_invalid_status()
    {
        var me = await _admin.GetFromJsonAsync<JsonElement>("/api/me");
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var adminId = db.Users.Single(u => u.Email == AdminEmail).Id;

        (await _admin.PostAsJsonAsync($"/api/admin/users/{adminId}/suspend", new { suspended = true }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        var id = await CreatePublicReport();
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/status", new { status = "99" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/status", new { status = "AUTHORITY" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Admin_can_get_stats_users_and_actions()
    {
        var statsRes = await _admin.GetAsync("/api/admin/stats");
        statsRes.StatusCode.Should().Be(HttpStatusCode.OK);
        var stats = await statsRes.Content.ReadFromJsonAsync<JsonElement>();
        stats.GetProperty("reports").GetProperty("total").GetInt32().Should().BeGreaterThanOrEqualTo(0);

        var usersRes = await _admin.GetAsync("/api/admin/users?q=admin");
        usersRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var actRes = await _admin.GetAsync("/api/admin/moderation-actions");
        actRes.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Admin_can_crud_severities()
    {
        var createRes = await _admin.PostAsJsonAsync("/api/admin/severities", new
        {
            categoryKey = "water",
            key = "urgent",
            nameEs = "Urgente",
            nameEn = "Urgent",
            sortOrder = 99,
        });
        createRes.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = await createRes.Content.ReadFromJsonAsync<JsonElement>();
        var id = created.GetProperty("id").GetInt32();

        var listRes = await _admin.GetAsync("/api/admin/severities");
        listRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var updateRes = await _admin.PutAsJsonAsync($"/api/admin/severities/{id}", new
        {
            categoryKey = "water",
            key = "urgent",
            nameEs = "Muy Urgente",
            nameEn = "Very Urgent",
            sortOrder = 100,
        });
        updateRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var deleteRes = await _admin.DeleteAsync($"/api/admin/severities/{id}");
        deleteRes.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Admin_report_filters_and_mutations_edge_cases()
    {
        var id = await CreatePublicReport();

        (await _admin.GetAsync("/api/admin/reports?status=SOCIAL&category=water&visibility=public")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.GetAsync("/api/admin/reports?visibility=private")).StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.GetAsync("/api/admin/reports?visibility=hidden")).StatusCode.Should().Be(HttpStatusCode.OK);

        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = (bool?)null }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = true, reason = new string('x', 501) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{Guid.NewGuid()}/visibility", new { hidden = true }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = true, reason = "spam" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = false, reason = "cleared" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/visibility", new { hidden = false, reason = "cleared" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/status", new { status = "AUTHORITY", authorityFolio = "F-12345" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{id}/status", new { status = "AUTHORITY", authorityFolio = "F-12345" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _admin.PostAsJsonAsync($"/api/admin/reports/{Guid.NewGuid()}/status", new { status = "RESOLVED" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Admin_user_suspend_and_severity_validation_edge_cases()
    {
        (await _admin.PostAsJsonAsync($"/api/admin/users/{Guid.NewGuid()}/suspend", new { suspended = (bool?)null }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync($"/api/admin/users/{Guid.NewGuid()}/suspend", new { suspended = true, reason = new string('r', 501) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync($"/api/admin/users/{Guid.NewGuid()}/suspend", new { suspended = true }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "INVALID KEY!", nameEs = "Es", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "ok", nameEs = "", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "ok", nameEs = "Es", nameEn = "" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "ok", nameEs = "Es", nameEn = "En", sortOrder = -1 }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "unknown-cat", key = "ok", nameEs = "Es", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "dup-key", nameEs = "Es", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.Created);
        (await _admin.PostAsJsonAsync("/api/admin/severities", new { categoryKey = "water", key = "dup-key", nameEs = "Es", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);

        (await _admin.DeleteAsync("/api/admin/severities/999999")).StatusCode.Should().Be(HttpStatusCode.NotFound);

        (await _admin.PutAsJsonAsync("/api/admin/severities/999999", new { categoryKey = "water", key = "none", nameEs = "Es", nameEn = "En" }))
            .StatusCode.Should().Be(HttpStatusCode.NotFound);
    }
}
