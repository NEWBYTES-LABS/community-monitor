using System.Text;
using System.Threading.RateLimiting;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Configuration;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authentication.OAuth.Claims;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddOpenApi();
builder.Services.AddHealthChecks();

builder.Services.AddOptions<AppOptions>()
    .Configure<IConfiguration>((options, config) =>
    {
        options.DbConnectionString = config["DB_CONNECTION_STRING"];
        options.AwsS3BucketName = config["AWS_S3_BUCKET_NAME"];
        options.JwtSecret = config["JWT_SECRET"];
        options.RateLimitPerHour = config.GetValue("RATE_LIMIT_PER_HOUR", 60);
        options.ReportsPerDay = config.GetValue("REPORTS_PER_DAY", 10);
        options.ReportsPerDayPerPhone = config.GetValue("REPORTS_PER_DAY_PER_PHONE", 25);
        options.ReportDuplicateRadiusMeters = config.GetValue("REPORT_DUPLICATE_RADIUS_METERS", 100.0);
        options.ServiceAreaMinLat = config.GetValue("SERVICE_AREA_MIN_LAT", -90.0);
        options.ServiceAreaMaxLat = config.GetValue("SERVICE_AREA_MAX_LAT", 90.0);
        options.ServiceAreaMinLng = config.GetValue("SERVICE_AREA_MIN_LNG", -180.0);
        options.ServiceAreaMaxLng = config.GetValue("SERVICE_AREA_MAX_LNG", 180.0);
    })
    .ValidateDataAnnotations()
    .ValidateOnStart();

builder.Services.AddDbContext<AppDbContext>((sp, options) =>
    options.UseNpgsql(
        sp.GetRequiredService<IOptions<AppOptions>>().Value.DbConnectionString,
        npgsql => npgsql.UseNetTopologySuite()));

builder.Services.AddMemoryCache();
builder.Services.AddScoped<JwtTokenService>();
builder.Services.AddScoped<RefreshTokenService>();
builder.Services.AddSingleton<CommunityMonitor.Api.Storage.IEvidenceStorage,
    CommunityMonitor.Api.Storage.S3EvidenceStorage>();
builder.Services.AddHttpClient<IOtpSender, WhatsAppOtpSender>();
builder.Services.AddHttpClient<CommunityMonitor.Api.Email.IEmailSender,
    CommunityMonitor.Api.Email.MailgunEmailSender>(client =>
    client.Timeout = TimeSpan.FromSeconds(10));
builder.Services.AddHttpClient<IRecaptchaVerifier, RecaptchaVerifier>(client =>
    client.Timeout = TimeSpan.FromSeconds(10));

builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.AddPolicy("auth", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = 10,
                Window = TimeSpan.FromMinutes(1),
                QueueLimit = 0,
            }));
    options.AddPolicy("reports", context =>
        RateLimitPartition.GetFixedWindowLimiter(
            context.User.FindFirst("sub")?.Value
                ?? context.Connection.RemoteIpAddress?.ToString()
                ?? "unknown",
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = Math.Max(1, context.RequestServices
                    .GetRequiredService<IOptions<AppOptions>>().Value.RateLimitPerHour),
                Window = TimeSpan.FromHours(1),
                QueueLimit = 0,
            }));
});

builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<AppOptions>>((jwt, appOptions) =>
    {
        jwt.MapInboundClaims = false;
        jwt.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = "community-monitor",
            ValidAudience = "community-monitor",
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(appOptions.Value.JwtSecret!)),
            ValidateLifetime = true,
            RoleClaimType = "role",
            NameClaimType = "sub",
        };
    });

var auth = builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme);
auth.AddJwtBearer();
auth.AddCookie(AuthEndpoints.ExternalCookieScheme, options =>
    options.Cookie.SecurePolicy = CookieSecurePolicy.Always);
var googleClientId = builder.Configuration["GOOGLE_CLIENT_ID"];
if (!string.IsNullOrEmpty(googleClientId))
{
    auth.AddGoogle(options =>
    {
        options.ClientId = googleClientId;
        options.ClientSecret = builder.Configuration["GOOGLE_CLIENT_SECRET"]!;
        options.SignInScheme = AuthEndpoints.ExternalCookieScheme;
        options.CallbackPath = "/api/auth/google/callback-google";
        Microsoft.AspNetCore.Authentication.ClaimActionCollectionMapExtensions.MapJsonKey(
            options.ClaimActions, "email_verified", "email_verified");
    });
}

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("admin", p => p.RequireRole("Admin"));

var corsOrigins = (builder.Configuration["CORS_ALLOWED_ORIGINS"] ?? "")
    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
var corsEnabled = corsOrigins.Length > 0;
if (corsEnabled)
{
    builder.Services.AddCors(options => options.AddDefaultPolicy(p =>
        p.WithOrigins(corsOrigins).WithMethods("GET", "POST", "PUT", "DELETE").WithHeaders("Authorization", "Content-Type", "X-Recaptcha-Token")));
}

await using var app = builder.Build();

// `--migrate` (used by the deploy "migrate" job) applies migrations + seeds, then exits
// without serving traffic. RUN_MIGRATIONS=true keeps the legacy migrate-on-start behaviour.
var migrateOnly = args.Contains("--migrate");
if (migrateOnly || app.Environment.IsDevelopment() || app.Configuration["RUN_MIGRATIONS"] == "true")
{
    using var scope = app.Services.CreateScope();
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
    await AdminSeeder.SeedAsync(db, app.Configuration, app.Logger);
    await ZoneSeeder.SeedAsync(db, app.Logger, app.Configuration["ZONES_SEED_FILE"]);
}

if (migrateOnly)
{
    return;
}

var appOptions = app.Services.GetRequiredService<IOptions<AppOptions>>().Value;
if (!app.Environment.IsDevelopment()
    && appOptions.ServiceAreaMinLat <= -90.0
    && appOptions.ServiceAreaMaxLat >= 90.0
    && appOptions.ServiceAreaMinLng <= -180.0
    && appOptions.ServiceAreaMaxLng >= 180.0)
{
    app.Logger.LogWarning(
        "Global default SERVICE_AREA_* bounds (-90..90, -180..180) are active; reports are accepted worldwide.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

var fwd = new ForwardedHeadersOptions
{
    ForwardedHeaders = Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedFor
        | Microsoft.AspNetCore.HttpOverrides.ForwardedHeaders.XForwardedProto,
};
fwd.KnownIPNetworks.Add(new System.Net.IPNetwork(new System.Net.IPAddress([10, 0, 0, 0]), 8));
fwd.KnownIPNetworks.Add(new System.Net.IPNetwork(new System.Net.IPAddress([172, 16, 0, 0]), 12));
fwd.KnownIPNetworks.Add(new System.Net.IPNetwork(new System.Net.IPAddress([192, 168, 0, 0]), 16));
app.UseForwardedHeaders(fwd);

app.UseRateLimiter();
if (corsEnabled) app.UseCors();
app.UseAuthentication();
app.UseAuthorization();
app.UseMiddleware<SuspensionMiddleware>();

app.MapHealthChecks("/healthz");
app.MapAuthEndpoints();
app.MapProfileEndpoints();
CommunityMonitor.Api.Reports.ReportEndpoints.MapReportEndpoints(app);
CommunityMonitor.Api.Admin.AdminEndpoints.MapAdminEndpoints(app);

await app.RunAsync();

public partial class Program
{
    protected Program() { }
}

