using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using System.Security.Cryptography;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using CommunityMonitor.Api.Email;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Google;
using Microsoft.EntityFrameworkCore;

namespace CommunityMonitor.Api.Auth;

public static partial class AuthEndpoints
{
    public const string ExternalCookieScheme = "ExternalCookie";

    [System.Text.RegularExpressions.GeneratedRegex(@"^/[a-zA-Z0-9/_.-]*$", System.Text.RegularExpressions.RegexOptions.None, matchTimeoutMilliseconds: 1000)]
    private static partial System.Text.RegularExpressions.Regex SafeReturnUrlRegex();

    public sealed record RegisterServices(
        AppDbContext Db,
        JwtTokenService Tokens,
        RefreshTokenService RefreshTokens,
        IRecaptchaVerifier Captcha,
        IEmailSender EmailSender,
        ILoggerFactory LoggerFactory,
        IConfiguration Config);

    public sealed record ForgotPasswordServices(
        AppDbContext Db,
        IEmailSender Email,
        IRecaptchaVerifier Captcha,
        IConfiguration Config,
        ILoggerFactory LoggerFactory);

    public sealed record GoogleCallbackServices(
        AppDbContext Db,
        JwtTokenService Tokens,
        RefreshTokenService RefreshTokens,
        IEmailSender EmailSender,
        ILoggerFactory LoggerFactory,
        IConfiguration Config);

    public static RouteGroupBuilder MapAuthEndpoints(this IEndpointRouteBuilder routes)
    {
        var group = routes.MapGroup("/api/auth").RequireRateLimiting("auth");

        group.MapPost("/register", Register);
        group.MapPost("/login", Login);
        group.MapPost("/refresh", Refresh);
        group.MapPost("/logout", Logout);
        group.MapPost("/otp/request", RequestOtp);
        group.MapPost("/otp/verify", VerifyOtp);
        group.MapPost("/password/forgot", ForgotPassword);
        group.MapPost("/password/reset", ResetPassword);
        group.MapGet("/google/login", GoogleLogin);
        group.MapGet("/google/callback", GoogleCallback);
        return group;
    }

    public static void MapProfileEndpoints(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/me", GetMe).RequireAuthorization();
    }

    private static async Task<IResult?> CheckCaptcha(
        HttpContext http, IRecaptchaVerifier captcha, string action, CancellationToken ct = default)
    {
        var ok = await captcha.VerifyAsync(
            http.Request.Headers["X-Recaptcha-Token"].FirstOrDefault(),
            action,
            http.Connection.RemoteIpAddress?.ToString(),
            ct);
        return ok ? null : Results.Json(new { error = "captcha_failed" }, statusCode: StatusCodes.Status400BadRequest);
    }

    internal static bool IsAdminEmail(string email, IConfiguration config) =>
        (config["ADMIN_EMAILS"] ?? "")
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(email, StringComparer.OrdinalIgnoreCase);

    private static async Task<IResult> Register(
        RegisterRequest request,
        HttpContext http,
        [AsParameters] RegisterServices services)
    {
        if (await CheckCaptcha(http, services.Captcha, "register", http.RequestAborted) is { } captchaError)
            return captchaError;

        if (string.IsNullOrWhiteSpace(request.Alias) || request.Alias.Trim().Length > 64)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["alias"] = ["Alias required, max 64 chars"] });
        if (string.IsNullOrWhiteSpace(request.Email) || !new EmailAddressAttribute().IsValid(request.Email))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["email"] = ["Valid email is required"] });
        if (string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["password"] = ["Password must be at least 8 characters"] });
        if (string.IsNullOrWhiteSpace(request.TermsVersion) || string.IsNullOrWhiteSpace(request.PrivacyVersion))
            return Results.ValidationProblem(new Dictionary<string, string[]> { ["consent"] = ["Terms and privacy acceptance required"] });

        var email = request.Email.Trim().ToLowerInvariant();
        if (await services.Db.Users.AnyAsync(u => u.Email == email, http.RequestAborted))
            return Results.Conflict(new { error = "email_taken" });

        var user = new User
        {
            Id = Guid.NewGuid(),
            Alias = request.Alias.Trim(),
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password),

            Role = UserRole.User,
        };

        user.Consents.Add(new Consent { Id = Guid.NewGuid(), DocKey = "terms", Version = request.TermsVersion });
        user.Consents.Add(new Consent { Id = Guid.NewGuid(), DocKey = "privacy", Version = request.PrivacyVersion });

        services.Db.Users.Add(user);
        try
        {
            await services.Db.SaveChangesAsync(http.RequestAborted);
        }
        catch (DbUpdateException)
        {
            return Results.Conflict(new { error = "email_taken" });
        }

        await SendWelcomeEmail(user, services.EmailSender, services.Config, services.LoggerFactory.CreateLogger("AuthEndpoints"), http.RequestAborted);

        return Results.Ok(await ToAuthResponse(user, services.Tokens, services.RefreshTokens));
    }

    private static async Task<IResult> Login(
        LoginRequest request,
        AppDbContext db,
        JwtTokenService tokens,
        RefreshTokenService refreshTokens)
    {
        if (string.IsNullOrWhiteSpace(request.Identifier) || string.IsNullOrEmpty(request.Password))
            return Results.Unauthorized();

        var identifier = request.Identifier.Trim().ToLowerInvariant();
        var phone = NormalizePhone(request.Identifier);
        var user = await db.Users.FirstOrDefaultAsync(u => u.Email == identifier
            || u.Phone == request.Identifier.Trim()
            || (phone != null && u.Phone == phone));
        if (user?.PasswordHash is null || !BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            return Results.Unauthorized();
        if (user.SuspendedAt is not null)
            return Results.Forbid();

        return Results.Ok(await ToAuthResponse(user, tokens, refreshTokens, request.RememberMe));
    }

    internal static string? NormalizePhone(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return null;
        var digits = new string(raw.Where(char.IsDigit).ToArray());
        if (digits.Length == 10)
            digits = "52" + digits;
        else if (digits.Length == 13 && digits.StartsWith("521", StringComparison.Ordinal))
            digits = "52" + digits[3..];
        return digits.Length is >= 8 and <= 15 ? digits : null;
    }

    private static async Task<IResult> RequestOtp(
        OtpRequest request,
        HttpContext http,
        AppDbContext db,
        IOtpSender sender,
        IRecaptchaVerifier captcha,
        IConfiguration config,
        CancellationToken ct)
    {
        if (await CheckCaptcha(http, captcha, "otp_request", ct) is { } captchaError)
            return captchaError;

        var phone = NormalizePhone(request.Phone);
        if (phone is null)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["phone"] = ["Valid phone number required (8-15 digits, with country code)"] });

        var now = DateTimeOffset.UtcNow;

        var cutoff = now - TimeSpan.FromDays(1);
        await db.OtpCodes
            .Where(o => o.ExpiresAt < cutoff)
            .ExecuteDeleteAsync(ct);

        var recent = await db.OtpCodes.AnyAsync(
            o => o.Phone == phone && o.CreatedAt > now - TimeSpan.FromSeconds(60), ct);
        if (recent)
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);

        var dayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, TimeSpan.Zero);
        var todayCount = await db.OtpCodes.CountAsync(o => o.Phone == phone && o.CreatedAt >= dayStart, ct);
        if (todayCount >= config.GetValue("OTP_PER_PHONE_PER_DAY", 5))
            return Results.StatusCode(StatusCodes.Status429TooManyRequests);

        var code = System.Security.Cryptography.RandomNumberGenerator
            .GetInt32(0, 1_000_000).ToString("D6");

        var ttl = TimeSpan.FromMinutes(config.GetValue("OTP_CODE_TTL_MINUTES", 10));
        var otp = new OtpCode
        {
            Id = Guid.NewGuid(),
            Phone = phone,
            CodeHash = RefreshTokenService.Hash(code),
            ExpiresAt = now + ttl,
        };
        db.OtpCodes.Add(otp);
        await db.SaveChangesAsync(ct);

        var sent = false;
        try
        {
            sent = await sender.SendCodeAsync(phone, code, ct);
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            sent = false;
        }
        if (!sent)
        {
            db.OtpCodes.Remove(otp);
            await db.SaveChangesAsync(ct);
            return Results.Json(new { error = "otp_unavailable" },
                statusCode: StatusCodes.Status503ServiceUnavailable);
        }
        return Results.Ok(new { status = "sent" });
    }

    private static async Task<bool> VerifyOtpCodeMatchAsync(AppDbContext db, OtpCode otp, string code, DateTimeOffset now)
    {
        var hash = RefreshTokenService.Hash(code.Trim());
        if (string.Equals(otp.CodeHash, hash, StringComparison.Ordinal))
        {
            otp.ConsumedAt = now;
            return true;
        }

        var updated = await db.OtpCodes
            .Where(o => o.Id == otp.Id && o.ConsumedAt == null && o.Attempts < 5)
            .ExecuteUpdateAsync(s => s.SetProperty(o => o.Attempts, o => o.Attempts + 1));
        if (updated > 0)
        {
            await db.OtpCodes
                .Where(o => o.Id == otp.Id && o.Attempts >= 5)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.ConsumedAt, now));
        }
        return false;
    }

    private static async Task<(User? user, IResult? error)> GetOrCreateOtpUserAsync(
        AppDbContext db, string phone, OtpVerifyRequest request)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
        if (user is not null)
            return (user, null);

        if (string.IsNullOrWhiteSpace(request.TermsVersion) || string.IsNullOrWhiteSpace(request.PrivacyVersion))
        {
            return (null, Results.ValidationProblem(new Dictionary<string, string[]>
            { ["consent"] = ["Terms and privacy acceptance required"] }));
        }

        var alias = $"anon-{System.Security.Cryptography.RandomNumberGenerator.GetHexString(8)}";
        while (await db.Users.AnyAsync(u => u.Alias == alias))
            alias = $"anon-{System.Security.Cryptography.RandomNumberGenerator.GetHexString(8)}";

        user = new User
        {
            Id = Guid.NewGuid(),
            Alias = alias,
            Phone = phone,
            Role = UserRole.User,
        };
        user.Consents.Add(new Consent { Id = Guid.NewGuid(), DocKey = "terms", Version = request.TermsVersion });
        user.Consents.Add(new Consent { Id = Guid.NewGuid(), DocKey = "privacy", Version = request.PrivacyVersion });
        db.Users.Add(user);
        return (user, null);
    }

    private static async Task<IResult> VerifyOtp(
        OtpVerifyRequest request,
        AppDbContext db,
        JwtTokenService tokens,
        RefreshTokenService refreshTokens)
    {
        var phone = NormalizePhone(request.Phone);
        if (phone is null || string.IsNullOrWhiteSpace(request.Code))
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["code"] = ["Phone and code are required"] });

        var now = DateTimeOffset.UtcNow;
        var otp = await db.OtpCodes
            .Where(o => o.Phone == phone && o.ConsumedAt == null)
            .OrderByDescending(o => o.CreatedAt)
            .FirstOrDefaultAsync();
        if (otp is null || otp.ExpiresAt <= now || otp.Attempts >= 5)
            return Results.Unauthorized();

        if (!await VerifyOtpCodeMatchAsync(db, otp, request.Code, now))
            return Results.Unauthorized();

        var (user, error) = await GetOrCreateOtpUserAsync(db, phone, request);
        if (error is not null)
            return error;

        if (user!.SuspendedAt is not null)
            return Results.Forbid();

        try
        {
            await db.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            var winner = await db.Users.FirstOrDefaultAsync(u => u.Phone == phone);
            if (winner is null)
                return Results.Conflict(new { error = "phone_taken" });
            if (winner.SuspendedAt is not null)
                return Results.Forbid();
            user = winner;
        }
        return Results.Ok(await ToAuthResponse(user, tokens, refreshTokens));
    }

    private static async Task<IResult> ForgotPassword(
        ForgotPasswordRequest request,
        HttpContext http,
        [AsParameters] ForgotPasswordServices services,
        CancellationToken ct)
    {
        if (await CheckCaptcha(http, services.Captcha, "password_reset", ct) is { } captchaError)
            return captchaError;

        var logger = services.LoggerFactory.CreateLogger("AuthEndpoints");
        var ok = Results.Ok(new { status = "sent" });
        var address = request.Email?.Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(address) || !new EmailAddressAttribute().IsValid(address))
            return ok;

        var user = await services.Db.Users.FirstOrDefaultAsync(u => u.Email == address, ct);
        if (user?.PasswordHash is null)
            return ok;

        var now = DateTimeOffset.UtcNow;
        var recent = await services.Db.PasswordResetTokens.AnyAsync(
            t => t.UserId == user.Id && t.CreatedAt > now - TimeSpan.FromSeconds(60), ct);
        if (recent)
            return ok;

        var raw = Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));
        var ttl = TimeSpan.FromMinutes(services.Config.GetValue("PASSWORD_RESET_TTL_MINUTES", 60));
        services.Db.PasswordResetTokens.Add(new PasswordResetToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            TokenHash = RefreshTokenService.Hash(raw),
            ExpiresAt = now + ttl,
        });
        await services.Db.SaveChangesAsync(ct);

        var baseUrl = AppBaseUrl(services.Config);
        var resetUrl = $"{baseUrl}/reset-password#{Uri.EscapeDataString(raw)}";
        var (appName, appCompany, primaryColor) = ResolveEmailBranding(services.Config);
        var (subject, html) = EmailTemplates.PasswordReset(
            user.Alias, resetUrl, (int)ttl.TotalMinutes, appName, appCompany, primaryColor);
        try
        {
            if (!await services.Email.SendAsync(user.Email!, subject, html, ct))
                logger.LogWarning("Password reset email to {Email} failed", user.Email);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Password reset email to {Email} failed", user.Email);
        }
        return ok;
    }

    private static async Task<IResult> ResetPassword(
        ResetPasswordRequest request,
        AppDbContext db,
        RefreshTokenService refreshTokens)
    {
        if (string.IsNullOrWhiteSpace(request.Token)
            || string.IsNullOrWhiteSpace(request.Password) || request.Password.Length < 8)
            return Results.ValidationProblem(new Dictionary<string, string[]>
            { ["password"] = ["Password must be at least 8 characters"] });

        var hash = RefreshTokenService.Hash(request.Token);
        var now = DateTimeOffset.UtcNow;
        var token = await db.PasswordResetTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (token is null || token.ExpiresAt <= now || token.ConsumedAt is not null)
            return Results.Unauthorized();

        token.User.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.Password);
        token.ConsumedAt = now;
        await db.SaveChangesAsync();
        await db.PasswordResetTokens
            .Where(t => t.UserId == token.UserId && t.ConsumedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.ConsumedAt, now));
        await refreshTokens.RevokeAllForUserAsync(token.UserId);
        return Results.Ok(new { status = "reset" });
    }

    internal static (string AppName, string? AppCompany, string? PrimaryColor) ResolveEmailBranding(
        IConfiguration config)
    {
        var appName = !string.IsNullOrWhiteSpace(config["APP_NAME"])
            ? config["APP_NAME"]!.Trim()
            : "Community Monitor";
        var appCompany = !string.IsNullOrWhiteSpace(config["APP_COMPANY"])
            ? config["APP_COMPANY"]!.Trim()
            : null;
        string? primaryColor = null;
        if (!string.IsNullOrWhiteSpace(config["APP_PRIMARY_COLOR"]))
        {
            primaryColor = config["APP_PRIMARY_COLOR"]!.Trim();
        }
        else if (!string.IsNullOrWhiteSpace(config["VITE_THEME_PRIMARY_COLOR"]))
        {
            primaryColor = config["VITE_THEME_PRIMARY_COLOR"]!.Trim();
        }
        return (appName, appCompany, primaryColor);
    }

    internal static string AppBaseUrl(IConfiguration config)
    {
        var configuredUrl = config["APP_BASE_URL"];
        if (!string.IsNullOrWhiteSpace(configuredUrl))
        {
            var trimmed = configuredUrl.Trim();
            if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri)
                && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps)
                && string.IsNullOrEmpty(uri.UserInfo)
                && trimmed.Split("://", 2) is [_, var rest]
                && !rest.Split(['/', '?', '#'], 2)[0].Contains('@')
                && string.IsNullOrEmpty(uri.Query)
                && string.IsNullOrEmpty(uri.Fragment))
            {
                return uri.GetLeftPart(UriPartial.Path).TrimEnd('/');
            }
        }

        var configuredDomain = config["WEB_DOMAIN"];
        if (!string.IsNullOrWhiteSpace(configuredDomain))
        {
            var host = configuredDomain.Trim();
            var hostType = Uri.CheckHostName(host);
            if (hostType == UriHostNameType.IPv6)
            {
                return $"https://[{host.Trim('[', ']')}]";
            }
            if (hostType is UriHostNameType.Dns or UriHostNameType.IPv4)
            {
                return $"https://{host}";
            }
        }

        return "http://localhost:5173";
    }

    internal static async Task SendWelcomeEmail(
        User user, IEmailSender email, IConfiguration config, ILogger logger,
        CancellationToken ct = default)
    {
        if (user.Email is null)
            return;
        try
        {
            var (appName, appCompany, primaryColor) = ResolveEmailBranding(config);
            var appUrl = AppBaseUrl(config);
            var (subject, html) = EmailTemplates.Welcome(user.Alias, appName, appUrl, appCompany, primaryColor);
            if (!await email.SendAsync(user.Email, subject, html, ct))
                logger.LogWarning("Welcome email to {Email} failed", user.Email);
        }
        catch (Exception ex)
        {
            logger.LogWarning(ex, "Welcome email to {Email} failed", user.Email);
        }
    }

    private static async Task<IResult> Refresh(
        RefreshRequest request,
        AppDbContext db,
        JwtTokenService tokens,
        RefreshTokenService refreshTokens)
    {
        if (string.IsNullOrWhiteSpace(request.RefreshToken))
            return Results.Unauthorized();

        var hash = RefreshTokenService.Hash(request.RefreshToken);
        var existing = await db.RefreshTokens
            .Include(t => t.User)
            .FirstOrDefaultAsync(t => t.TokenHash == hash);
        if (existing is null || existing.User.SuspendedAt is not null)
            return Results.Unauthorized();

        var rotated = await refreshTokens.RotateAsync(request.RefreshToken, existing.User);
        if (rotated is null)
            return Results.Unauthorized();

        var user = existing.User;
        return Results.Ok(new
        {
            token = tokens.IssueToken(user),
            refreshToken = rotated.Value.Raw,
        });
    }

    private static async Task<IResult> Logout(
        RefreshRequest request, RefreshTokenService refreshTokens)
    {
        if (!string.IsNullOrWhiteSpace(request.RefreshToken))
            await refreshTokens.RevokeAsync(request.RefreshToken);
        return Results.NoContent();
    }

    internal static IResult GoogleLogin(string? returnUrl)
    {
        var props = new AuthenticationProperties
        {
            RedirectUri = $"/api/auth/google/callback?returnUrl={Uri.EscapeDataString(returnUrl ?? "/")}",
        };
        return Results.Challenge(props, [GoogleDefaults.AuthenticationScheme]);
    }

    internal static async Task<(User? user, bool created, IResult? conflict)> FindOrCreateGoogleUserAsync(
        AppDbContext db, string email, string sub, CancellationToken ct)
    {
        var user = await db.Users.FirstOrDefaultAsync(u => u.OAuthSub == sub, ct);
        if (user is not null)
            return (user, false, null);

        var existing = await db.Users.FirstOrDefaultAsync(u => u.Email == email, ct);
        if (existing is not null)
        {
            if (existing.PasswordHash is not null)
                return (null, false, Results.Conflict(new { error = "account_exists_sign_in_with_password" }));
            existing.OAuthSub = sub;
            return (existing, false, null);
        }

        var aliasBase = email.Split('@')[0];
        var alias = aliasBase;
        var i = 1;
        while (await db.Users.AnyAsync(u => u.Alias == alias, ct))
            alias = $"{aliasBase}{++i}";

        var newUser = new User
        {
            Id = Guid.NewGuid(),
            Alias = alias,
            Email = email,
            OAuthSub = sub,
        };
        db.Users.Add(newUser);
        return (newUser, true, null);
    }

    internal static async Task<IResult> GoogleCallback(
        HttpContext http,
        [AsParameters] GoogleCallbackServices services,
        string? returnUrl)
    {
        var result = await http.AuthenticateAsync(ExternalCookieScheme);
        if (!result.Succeeded || result.Principal is null)
            return Results.Unauthorized();

        var email = result.Principal.FindFirstValue(ClaimTypes.Email)?.ToLowerInvariant();
        var sub = result.Principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var emailVerified = bool.TryParse(
            result.Principal.FindFirstValue("email_verified"), out var v) && v;
        if (email is null || sub is null || !emailVerified)
            return Results.Unauthorized();

        var ct = http.RequestAborted;
        var (user, created, conflict) = await FindOrCreateGoogleUserAsync(services.Db, email, sub, ct);
        if (conflict is not null)
            return conflict;

        user!.Role = IsAdminEmail(email, services.Config) ? UserRole.Admin : UserRole.User;

        if (user.SuspendedAt is not null)
            return Results.Forbid();

        await services.Db.SaveChangesAsync(ct);
        await http.SignOutAsync(ExternalCookieScheme);

        if (created)
            await SendWelcomeEmail(user, services.EmailSender, services.Config, services.LoggerFactory.CreateLogger("AuthEndpoints"), ct);

        var safeReturn = returnUrl is not null
            && SafeReturnUrlRegex().IsMatch(returnUrl)
            && !returnUrl.StartsWith("//")
            ? returnUrl.TrimEnd('/')
            : "";
        var (_, rawRefresh) = await services.RefreshTokens.IssueAsync(user);
        var fragment = $"token={Uri.EscapeDataString(services.Tokens.IssueToken(user))}"
            + $"&refresh={Uri.EscapeDataString(rawRefresh)}"
            + $"&next={Uri.EscapeDataString(safeReturn)}";
        return Results.Redirect($"/auth/callback#{fragment}");
    }

    internal static async Task<IResult> GetMe(ClaimsPrincipal principal, AppDbContext db)
    {
        var sub = principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? principal.FindFirstValue("sub");
        if (!Guid.TryParse(sub, out var userId))
            return Results.Unauthorized();

        var user = await db.Users.FindAsync(userId);
        if (user is null)
            return Results.Unauthorized();

        return Results.Ok(new
        {
            user.Alias,
            user.Email,
            user.Phone,
            user.Level,
            role = user.Role.ToString(),
        });
    }

    private static async Task<object> ToAuthResponse(
        User user, JwtTokenService tokens, RefreshTokenService refreshTokens, bool rememberMe = true)
    {
        var (_, rawRefresh) = await refreshTokens.IssueAsync(user, rememberMe);
        return new
        {
            token = tokens.IssueToken(user),
            refreshToken = rawRefresh,
            user = new { user.Alias, user.Level, role = user.Role.ToString() },
        };
    }

    public sealed record RegisterRequest(
        string Alias,
        string? Email,
        string Password,
        string? TermsVersion,
        string? PrivacyVersion);

    public sealed record LoginRequest(string Identifier, string Password, bool RememberMe = true);
    public sealed record OtpRequest(string Phone);
    public sealed record OtpVerifyRequest(
        string Phone,
        string Code,
        string? TermsVersion,
        string? PrivacyVersion);
    public sealed record ForgotPasswordRequest(string? Email);
    public sealed record ResetPasswordRequest(string? Token, string? Password);
    public sealed record RefreshRequest(string RefreshToken);
}
