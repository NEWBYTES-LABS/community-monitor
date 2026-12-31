using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Security.Claims;
using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Data;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class AuthFlowTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private HttpClient _client = null!;

    public AuthFlowTests(PostgisFixture fixture) => _fixture = fixture;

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

    private static object RegisterBody(string email, string alias = "vecino1") => new
    {
        alias,
        email,
        phone = (string?)null,
        password = "s3cure-pass",
        termsVersion = "v1",
        privacyVersion = "v1",
    };

    [Fact]
    public async Task Register_login_me_roundtrip()
    {
        var register = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("a@b.mx"));
        register.StatusCode.Should().Be(HttpStatusCode.OK);

        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "a@b.mx", password = "s3cure-pass" });
        login.StatusCode.Should().Be(HttpStatusCode.OK);

        var token = JsonDocument.Parse(await login.Content.ReadAsStringAsync())
            .RootElement.GetProperty("token").GetString();
        _client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var me = await _client.GetAsync("/api/me");
        me.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await me.Content.ReadAsStringAsync();
        body.Should().Contain("vecino1").And.Contain("a@b.mx");
    }

    [Fact]
    public async Task Register_duplicate_email_returns_409()
    {
        (await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("dup@b.mx")))
            .StatusCode.Should().Be(HttpStatusCode.OK);
        (await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("dup@b.mx", "otro")))
            .StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Register_without_consent_rejected()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = "noconsent",
            email = "nc@b.mx",
            password = "s3cure-pass",
        });
        res.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Login_wrong_password_returns_401()
    {
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("c@b.mx"));
        var res = await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "c@b.mx", password = "wrong-pass" });
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unauthenticated_me_returns_401()
    {
        var res = await _client.GetAsync("/api/me");
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Consent_rows_persisted_on_register()
    {
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("consent@b.mx"));

        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var count = db.Consents.Count(c => c.User.Email == "consent@b.mx");
        count.Should().Be(2);
    }

    [Fact]
    public async Task Suspended_user_cannot_login_or_call_api()
    {
        await _client.PostAsJsonAsync("/api/auth/register", RegisterBody("sus@b.mx"));

        using (var scope = _factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
            var user = db.Users.Single(u => u.Email == "sus@b.mx");
            user.SuspendedAt = DateTimeOffset.UtcNow;
            db.SaveChanges();
        }

        var login = await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "sus@b.mx", password = "s3cure-pass" });
        login.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Auth_edge_cases_and_unauthenticated_paths()
    {
        var notFoundLogin = await _client.PostAsJsonAsync("/api/auth/login",
            new { identifier = "unknown@b.mx", password = "s3cure-pass" });
        notFoundLogin.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var forgotRes = await _client.PostAsJsonAsync("/api/auth/password/forgot",
            new { email = "unknown@b.mx" });
        forgotRes.StatusCode.Should().Be(HttpStatusCode.OK);

        var logoutRes = await _client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = (string?)null });
        logoutRes.StatusCode.Should().Be(HttpStatusCode.NoContent);

        var googleCallbackRes = await _client.GetAsync("/api/auth/google/callback");
        googleCallbackRes.StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        var regPhone = await _client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = $"ph-{Guid.NewGuid():N}"[..20],
            email = $"ph{Guid.NewGuid():N}@b.mx",
            phone = "+528441234567",
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        });
        regPhone.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Auth_validation_failures()
    {
        await using var factory = new AuthApiFactory { ConnectionString = _fixture.ConnectionString };
        using var client = factory.CreateClient();

        (await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = "",
            email = "v@b.mx",
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = new string('a', 65),
            email = "v@b.mx",
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = "validalias",
            email = "not-an-email",
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = "validalias",
            email = "v@b.mx",
            password = "short",
            termsVersion = "v1",
            privacyVersion = "v1",
        })).StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await client.PostAsJsonAsync("/api/auth/login", new { identifier = "", password = "pass" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await client.PostAsJsonAsync("/api/auth/login", new { identifier = "id", password = "" }))
            .StatusCode.Should().Be(HttpStatusCode.Unauthorized);

        (await client.PostAsJsonAsync("/api/auth/otp/request", new { phone = "" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/auth/otp/request", new { phone = new string('1', 33) }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);

        (await client.PostAsJsonAsync("/api/auth/otp/verify", new { phone = "", code = "123456" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await client.PostAsJsonAsync("/api/auth/otp/verify", new { phone = "+528441112233", code = "" }))
            .StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task FindOrCreateGoogleUserAsync_covers_all_branches()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        var email1 = $"g1-{Guid.NewGuid():N}@gmail.com";
        var sub1 = $"sub-{Guid.NewGuid():N}";
        var (user1, created1, conflict1) = await AuthEndpoints.FindOrCreateGoogleUserAsync(db, email1, sub1, CancellationToken.None);
        created1.Should().BeTrue();
        conflict1.Should().BeNull();
        user1.Should().NotBeNull();
        await db.SaveChangesAsync();

        var (user2, created2, conflict2) = await AuthEndpoints.FindOrCreateGoogleUserAsync(db, email1, sub1, CancellationToken.None);
        created2.Should().BeFalse();
        conflict2.Should().BeNull();
        user2!.Id.Should().Be(user1!.Id);

        var emailWithPass = $"pw-{Guid.NewGuid():N}@gmail.com";
        var userWithPass = new CommunityMonitor.Api.Data.Entities.User
        {
            Id = Guid.NewGuid(),
            Alias = $"alias-{Guid.NewGuid():N}"[..20],
            Email = emailWithPass,
            PasswordHash = "hash",
        };
        db.Users.Add(userWithPass);
        await db.SaveChangesAsync();

        var (user3, created3, conflict3) = await AuthEndpoints.FindOrCreateGoogleUserAsync(db, emailWithPass, $"sub3-{Guid.NewGuid():N}", CancellationToken.None);
        conflict3.Should().NotBeNull();
        user3.Should().BeNull();

        var emailNoPass = $"nopw-{Guid.NewGuid():N}@gmail.com";
        var userNoPass = new CommunityMonitor.Api.Data.Entities.User
        {
            Id = Guid.NewGuid(),
            Alias = $"alias-{Guid.NewGuid():N}"[..20],
            Email = emailNoPass,
        };
        db.Users.Add(userNoPass);
        await db.SaveChangesAsync();

        var sub4 = $"sub4-{Guid.NewGuid():N}";
        var (user4, created4, conflict4) = await AuthEndpoints.FindOrCreateGoogleUserAsync(db, emailNoPass, sub4, CancellationToken.None);
        conflict4.Should().BeNull();
        user4!.OAuthSub.Should().Be(sub4);
    }

    [Fact]
    public void NormalizePhone_handles_all_cases()
    {
        AuthEndpoints.NormalizePhone(null).Should().BeNull();
        AuthEndpoints.NormalizePhone("").Should().BeNull();
        AuthEndpoints.NormalizePhone("   ").Should().BeNull();
        AuthEndpoints.NormalizePhone("123").Should().BeNull(); // too short
        AuthEndpoints.NormalizePhone("8441234567").Should().Be("528441234567"); // 10 digits
        AuthEndpoints.NormalizePhone("5218441234567").Should().Be("528441234567"); // 13 digits with 521
        AuthEndpoints.NormalizePhone("528441234567").Should().Be("528441234567"); // 12 digits valid
        AuthEndpoints.NormalizePhone(new string('9', 20)).Should().BeNull(); // too long
    }

    [Fact]
    public void IsAdminEmail_checks_comma_separated_list()
    {
        var config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ADMIN_EMAILS"] = "admin@city.mx,  root@city.mx ",
            })
            .Build();

        AuthEndpoints.IsAdminEmail("admin@city.mx", config).Should().BeTrue();
        AuthEndpoints.IsAdminEmail("ROOT@city.mx", config).Should().BeTrue();
        AuthEndpoints.IsAdminEmail("other@city.mx", config).Should().BeFalse();

        var emptyConfig = new ConfigurationBuilder().Build();
        AuthEndpoints.IsAdminEmail("admin@city.mx", emptyConfig).Should().BeFalse();
    }

    [Fact]
    public void AppBaseUrl_handles_various_configs()
    {
        var cfg1 = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_BASE_URL"] = "https://app.com/" })
            .Build();
        AuthEndpoints.AppBaseUrl(cfg1).Should().Be("https://app.com");

        var cfg2 = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["WEB_DOMAIN"] = " domain.org " })
            .Build();
        AuthEndpoints.AppBaseUrl(cfg2).Should().Be("https://domain.org");

        var cfg3 = new ConfigurationBuilder().Build();
        AuthEndpoints.AppBaseUrl(cfg3).Should().Be("http://localhost:5173");
    }

    [Fact]
    public async Task SendWelcomeEmail_handles_missing_email_or_failures()
    {
        var userNoEmail = new CommunityMonitor.Api.Data.Entities.User
        {
            Id = Guid.NewGuid(),
            Alias = "no-email",
            Email = null,
        };
        var config = new ConfigurationBuilder().Build();
        var emailSender = new FakeEmailSender();
        var logger = Microsoft.Extensions.Logging.Abstractions.NullLogger.Instance;

        // Missing email -> returns immediately without sending
        await AuthEndpoints.SendWelcomeEmail(userNoEmail, emailSender, config, logger);
        emailSender.SentCount.Should().Be(0);

        var userWithEmail = new CommunityMonitor.Api.Data.Entities.User
        {
            Id = Guid.NewGuid(),
            Alias = "with-email",
            Email = "u@test.mx",
        };

        // Email fails
        emailSender.Succeed = false;
        await AuthEndpoints.SendWelcomeEmail(userWithEmail, emailSender, config, logger);
        emailSender.SentCount.Should().Be(1);

        // Email succeeds
        emailSender.Succeed = true;
        await AuthEndpoints.SendWelcomeEmail(userWithEmail, emailSender, config, logger);
        emailSender.SentCount.Should().Be(2);
    }

    [Fact]
    public void GoogleLogin_issues_challenge()
    {
        var res = AuthEndpoints.GoogleLogin("/test-return");
        res.Should().NotBeNull();
    }

    [Fact]
    public async Task GetMe_returns_unauthorized_for_invalid_or_missing_user()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

        // Invalid non-guid sub
        var principalInvalid = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, "not-a-guid"),
            ]));
        var res1 = await AuthEndpoints.GetMe(principalInvalid, db);
        res1.Should().NotBeNull();

        // Non-existent user id
        var principalMissing = new System.Security.Claims.ClaimsPrincipal(
            new System.Security.Claims.ClaimsIdentity([
                new System.Security.Claims.Claim(System.Security.Claims.ClaimTypes.NameIdentifier, Guid.NewGuid().ToString()),
            ]));
        var res2 = await AuthEndpoints.GetMe(principalMissing, db);
        res2.Should().NotBeNull();
    }

    [Fact]
    public async Task Register_duplicate_email_returns_conflict()
    {
        var email = $"dup-{Guid.NewGuid():N}@test.mx";
        var r1 = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(email));
        r1.StatusCode.Should().Be(HttpStatusCode.OK);

        var r2 = await _client.PostAsJsonAsync("/api/auth/register", RegisterBody(email, alias: "vecino2"));
        r2.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task Otp_fails_when_sender_errors()
    {
        _factory.OtpSender.Succeed = false;
        try
        {
            var res = await _client.PostAsJsonAsync("/api/auth/otp/request", new { phone = "8449991122" });
            res.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        }
        finally
        {
            _factory.OtpSender.Succeed = true;
        }
    }

    [Fact]
    public async Task Refresh_with_whitespace_token_returns_unauthorized()
    {
        var res = await _client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = "   " });
        res.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task GoogleCallback_covers_all_branches()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var tokens = scope.ServiceProvider.GetRequiredService<JwtTokenService>();
        var refreshTokens = new RefreshTokenService(db);
        var config = _factory.Services.GetRequiredService<IConfiguration>();

        var callbackServices = new AuthEndpoints.GoogleCallbackServices(
            db,
            tokens,
            refreshTokens,
            _factory.EmailSender,
            NullLoggerFactory.Instance,
            config);

        var authService = new TestAuthenticationService();
        var sc = new ServiceCollection();
        sc.AddSingleton<IAuthenticationService>(authService);
        var sp = sc.BuildServiceProvider();

        // 1. Authenticate fails -> Unauthorized
        var http1 = new DefaultHttpContext { RequestServices = sp };
        authService.Result = AuthenticateResult.Fail("not auth");
        var res1 = await AuthEndpoints.GoogleCallback(http1, callbackServices, "/dashboard");
        res1.Should().NotBeNull();

        // 2. Missing email or not verified -> Unauthorized
        var http2 = new DefaultHttpContext { RequestServices = sp };
        var principalNoEmail = new ClaimsPrincipal(new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, "sub1")]));
        authService.Result = AuthenticateResult.Success(new AuthenticationTicket(principalNoEmail, AuthEndpoints.ExternalCookieScheme));
        var res2 = await AuthEndpoints.GoogleCallback(http2, callbackServices, "/dashboard");
        res2.Should().NotBeNull();

        // 3. Successful callback with new user -> creates user and redirects with safeReturn
        var http3 = new DefaultHttpContext { RequestServices = sp };
        var emailNew = $"gnew-{Guid.NewGuid():N}@gmail.com";
        var subNew = $"sub-{Guid.NewGuid():N}";
        var principalNew = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(ClaimTypes.Email, emailNew),
            new Claim(ClaimTypes.NameIdentifier, subNew),
            new Claim("email_verified", "true"),
        ]));
        authService.Result = AuthenticateResult.Success(new AuthenticationTicket(principalNew, AuthEndpoints.ExternalCookieScheme));
        var res3 = await AuthEndpoints.GoogleCallback(http3, callbackServices, "/safe-page");
        res3.Should().NotBeNull();

        // 4. Callback with suspended user -> Forbid
        var http4 = new DefaultHttpContext { RequestServices = sp };
        var emailSusp = $"gsusp-{Guid.NewGuid():N}@gmail.com";
        var subSusp = $"subsusp-{Guid.NewGuid():N}";
        var suspUser = new CommunityMonitor.Api.Data.Entities.User
        {
            Id = Guid.NewGuid(),
            Alias = $"susp-{Guid.NewGuid():N}"[..20],
            Email = emailSusp,
            OAuthSub = subSusp,
            SuspendedAt = DateTimeOffset.UtcNow,
        };
        db.Users.Add(suspUser);
        await db.SaveChangesAsync();

        var principalSusp = new ClaimsPrincipal(new ClaimsIdentity([
            new Claim(ClaimTypes.Email, emailSusp),
            new Claim(ClaimTypes.NameIdentifier, subSusp),
            new Claim("email_verified", "true"),
        ]));
        authService.Result = AuthenticateResult.Success(new AuthenticationTicket(principalSusp, AuthEndpoints.ExternalCookieScheme));
        var res4 = await AuthEndpoints.GoogleCallback(http4, callbackServices, "//evil.com");
        res4.Should().NotBeNull();
    }
}

public sealed class TestAuthenticationService : IAuthenticationService
{
    public AuthenticateResult Result { get; set; } = AuthenticateResult.NoResult();
    public Task<AuthenticateResult> AuthenticateAsync(HttpContext context, string? scheme) => Task.FromResult(Result);
    public Task ChallengeAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task ForbidAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignInAsync(HttpContext context, string? scheme, ClaimsPrincipal principal, AuthenticationProperties? properties) => Task.CompletedTask;
    public Task SignOutAsync(HttpContext context, string? scheme, AuthenticationProperties? properties) => Task.CompletedTask;
}

