using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using AwesomeAssertions;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed partial class PasswordResetFlowTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private HttpClient _client = null!;

    public PasswordResetFlowTests(PostgisFixture fixture) => _fixture = fixture;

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

    private static object RegisterBody(string email, string alias) => new
    {
        alias,
        email,
        phone = (string?)null,
        password = "s3cure-pass",
        termsVersion = "v1",
        privacyVersion = "v1",
    };

    [GeneratedRegex(@"reset-password#([^\s""'<]+)", RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial Regex ResetTokenRegex();

    private string ExtractResetToken()
    {
        var html = _factory.EmailSender.LastHtml;
        html.Should().NotBeNull();
        var match = ResetTokenRegex().Match(html!);
        match.Success.Should().BeTrue("reset email should contain a reset link");
        return Uri.UnescapeDataString(match.Groups[1].Value);
    }

    [Fact]
    public async Task Register_sends_welcome_email()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("w@b.mx", "welc"));
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        _factory.EmailSender.LastTo.Should().Be("w@b.mx");
        _factory.EmailSender.LastSubject.Should().Contain("Bienvenido");
        _factory.EmailSender.LastHtml.Should().Contain("welc");
    }

    [Fact]
    public async Task Forgot_reset_roundtrip_updates_password_and_revokes_sessions()
    {
        var register = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("r@b.mx", "rst"));
        var refreshToken = JsonDocument.Parse(await register.Content.ReadAsStringAsync())
            .RootElement.GetProperty("refreshToken").GetString();

        var forgot = await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email = "r@b.mx" });
        forgot.StatusCode.Should().Be(HttpStatusCode.OK);
        _factory.EmailSender.LastTo.Should().Be("r@b.mx");
        var token = ExtractResetToken();

        var reset = await _client.PostAsJsonAsync("/api/auth/password/reset",
            new { token, password = "n3w-pass-456" });
        reset.StatusCode.Should().Be(HttpStatusCode.OK);

        (await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "r@b.mx", password = "s3cure-pass" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "r@b.mx", password = "n3w-pass-456" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);

        (await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Forgot_unknown_email_returns_200_without_sending()
    {
        _factory.EmailSender.Reset();
        var res = await _client.PostAsJsonAsync("/api/auth/password/forgot",
            new { email = "ghost@b.mx" });
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        _factory.EmailSender.SentCount.Should().Be(0);
    }

    [Fact]
    public async Task Reset_invalid_token_returns_401()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/password/reset",
            new { token = "bogus-token", password = "n3w-pass-456" });
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reset_token_cannot_be_reused()
    {
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("reuse@b.mx", "reuse"));
        await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email = "reuse@b.mx" });
        var token = ExtractResetToken();

        (await _client.PostAsJsonAsync("/api/auth/password/reset",
            new { token, password = "n3w-pass-456" }))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/auth/password/reset",
            new { token, password = "an0ther-pw" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Reset_short_password_returns_400()
    {
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("short@b.mx", "short"));
        await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email = "short@b.mx" });
        var token = ExtractResetToken();

        var res = await _client.PostAsJsonAsync("/api/auth/password/reset",
            new { token, password = "short" });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Forgot_password_edge_cases()
    {
        // Invalid email returns 200 OK to avoid leaking information
        var resInvalid = await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email = "not-an-email" });
        resInvalid.StatusCode.Should().Be(HttpStatusCode.OK);

        // Valid user request
        var email = $"fp-{Guid.NewGuid():N}@b.mx";
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(email, "fpuser"));

        var r1 = await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email });
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        // Immediate subsequent request hits 60s cooldown (returns OK)
        var r2 = await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email });
        r2.StatusCode.Should().Be(HttpStatusCode.OK);

        // Email failure handles gracefully
        _factory.EmailSender.Succeed = false;
        try
        {
            var emailFail = $"fpfail-{Guid.NewGuid():N}@b.mx";
            await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(emailFail, "fpfail"));
            var rFail = await _client.PostAsJsonAsync("/api/auth/password/forgot", new { email = emailFail });
            rFail.StatusCode.Should().Be(HttpStatusCode.OK);
        }
        finally
        {
            _factory.EmailSender.Succeed = true;
        }
    }
}
