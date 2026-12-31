using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Email;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace CommunityMonitor.Tests.Integration;

public sealed class AuthApiFactory : WebApplicationFactory<Program>
{
    public string ConnectionString { get; set; } = string.Empty;
    public int RateLimitPerHour { get; set; } = 1000;

    public FakeOtpSender OtpSender { get; } = new();

    public FakeEmailSender EmailSender { get; } = new();

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.ConfigureAppConfiguration((_, config) =>
            config.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["DB_CONNECTION_STRING"] = ConnectionString,
                ["AWS_S3_BUCKET_NAME"] = "test-bucket",
                ["JWT_SECRET"] = "integration-test-secret-key-0123456789",
                ["RATE_LIMIT_PER_HOUR"] = RateLimitPerHour.ToString(),
                ["ADMIN_EMAILS"] = AdminEmail ?? "",
                ["SERVICE_AREA_MIN_LAT"] = "24.77",
                ["SERVICE_AREA_MAX_LAT"] = "26.43",
                ["SERVICE_AREA_MIN_LNG"] = "-102.92",
                ["SERVICE_AREA_MAX_LNG"] = "-101.38",
            }));
        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IOtpSender>(OtpSender);
            services.AddSingleton<IEmailSender>(EmailSender);
            services.AddSingleton<CommunityMonitor.Api.Storage.IEvidenceStorage, FakeEvidenceStorage>();
        });
    }

    public string? AdminEmail { get; set; }
}

public sealed class FakeEvidenceStorage : CommunityMonitor.Api.Storage.IEvidenceStorage
{
    public (string Url, string Key) CreateUploadUrl(Guid reportId, string contentType) =>
        ($"https://example.com/upload/{reportId}", $"reports/{reportId}/fake-img.jpg");

    public Task<CommunityMonitor.Api.Storage.EvidenceObjectMeta?> GetObjectMetaAsync(string key, CancellationToken ct = default) =>
        Task.FromResult<CommunityMonitor.Api.Storage.EvidenceObjectMeta?>(
            new CommunityMonitor.Api.Storage.EvidenceObjectMeta(1024, "image/jpeg"));
}

public sealed class FakeOtpSender : IOtpSender
{
    public bool Succeed { get; set; } = true;
    public string? LastPhone { get; private set; }
    public string? LastCode { get; private set; }

    public Task<bool> SendCodeAsync(string phone, string code, CancellationToken ct = default)
    {
        LastPhone = phone;
        LastCode = code;
        return Task.FromResult(Succeed);
    }
}

public sealed class FakeEmailSender : IEmailSender
{
    public bool Succeed { get; set; } = true;
    public int SentCount { get; private set; }
    public string? LastTo { get; private set; }
    public string? LastSubject { get; private set; }
    public string? LastHtml { get; private set; }

    public void Reset()
    {
        SentCount = 0;
        LastTo = LastSubject = LastHtml = null;
    }

    public Task<bool> SendAsync(string to, string subject, string html, CancellationToken ct = default)
    {
        SentCount++;
        LastTo = to;
        LastSubject = subject;
        LastHtml = html;
        return Task.FromResult(Succeed);
    }
}
