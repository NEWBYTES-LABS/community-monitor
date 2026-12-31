using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.Extensions.DependencyInjection;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class OtpFlowTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private HttpClient _client = null!;

    public OtpFlowTests(PostgisFixture fixture) => _fixture = fixture;

    public Task InitializeAsync()
    {
        _factory = new AuthApiFactory { ConnectionString = _fixture.ConnectionString };
        _client = _factory.CreateClient();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _client.Dispose();
        await _factory.DisposeAsync();
    }

    private async Task<string> RequestCode(string phone)
    {
        var res = await _client.PostAsJsonAsync("/api/auth/otp/request", new { phone });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        return _factory.OtpSender.LastCode!;
    }

    private async Task<HttpResponseMessage> Verify(string phone, string code, bool consent = true) =>
        await _client.PostAsJsonAsync("/api/auth/otp/verify", new
        {
            phone,
            code,
            termsVersion = consent ? "v1" : null,
            privacyVersion = consent ? "v1" : null,
        });

    [Fact]
    public async Task Otp_roundtrip_creates_anon_user_and_saves_report()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        var code = await RequestCode(phone);

        var verify = await Verify(phone, code);
        verify.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = JsonDocument.Parse(await verify.Content.ReadAsStringAsync()).RootElement;
        _client.DefaultRequestHeaders.Authorization =
            new AuthenticationHeaderValue("Bearer", body.GetProperty("token").GetString());
        body.GetProperty("user").GetProperty("alias").GetString().Should().StartWith("anon-");

        var report = await _client.PostAsJsonAsync("/api/reports", new
        {
            categoryKey = "water",
            lat = 25.443,
            lng = -102.179,
            description = "fuga de agua",
        });
        report.StatusCode.Should().Be(HttpStatusCode.Created);

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var user = db.Users.Single(u => u.Phone == phone);
        user.Email.Should().BeNull();
        user.PasswordHash.Should().BeNull();
    }

    [Fact]
    public async Task Otp_verify_without_consent_rejected()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        var code = await RequestCode(phone);
        var res = await Verify(phone, code, consent: false);
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Otp_wrong_code_returns_401()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        await RequestCode(phone);
        var res = await Verify(phone, "000000");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Otp_consumed_code_cannot_be_reused()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        var code = await RequestCode(phone);
        (await Verify(phone, code)).StatusCode.Should().Be(HttpStatusCode.OK);
        (await Verify(phone, code)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Otp_request_cooldown_returns_429()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        await RequestCode(phone);
        var res = await _client.PostAsJsonAsync("/api/auth/otp/request", new { phone });
        res.StatusCode.Should().Be(HttpStatusCode.TooManyRequests);
    }

    [Fact]
    public async Task Otp_existing_phone_user_logs_in()
    {
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        var code = await RequestCode(phone);
        (await Verify(phone, code)).StatusCode.Should().Be(HttpStatusCode.OK);

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            db.OtpCodes.Add(new OtpCode
            {
                Id = Guid.NewGuid(),
                Phone = phone,
                CodeHash = RefreshTokenService.Hash("654321"),
                ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(10),
            });
            await db.SaveChangesAsync();
        }

        var res = await Verify(phone, "654321", consent: false);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Otp_sender_failure_returns_503()
    {
        _factory.OtpSender.Succeed = false;
        var phone = "5287" + Random.Shared.Next(1_000_000, 9_999_999);
        var res = await _client.PostAsJsonAsync("/api/auth/otp/request", new { phone });
        res.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }
}
