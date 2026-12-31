using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;

namespace CommunityMonitor.Tests.Unit;

public sealed class RecaptchaVerifierTests
{
    private static RecaptchaVerifier Verifier(
        string body, Dictionary<string, string?>? config = null, string envName = "Development")
    {
        var handler = new FakeHandler(body);
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(config ?? new Dictionary<string, string?>
            {
                ["RECAPTCHA_SECRET_KEY"] = "test-secret",
            })
            .Build();
        return new RecaptchaVerifier(
            new HttpClient(handler), cfg, new FakeEnv(envName),
            NullLogger<RecaptchaVerifier>.Instance);
    }

    [Fact]
    public async Task Accepts_valid_token_with_matching_action_and_score()
    {
        var v = Verifier("""{"success":true,"score":0.9,"action":"register"}""");
        (await v.VerifyAsync("tok", "register", "1.2.3.4")).Should().BeTrue();
    }

    [Fact]
    public async Task Rejects_low_score()
    {
        var v = Verifier("""{"success":true,"score":0.2,"action":"register"}""");
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Rejects_action_mismatch()
    {
        var v = Verifier("""{"success":true,"score":0.9,"action":"other"}""");
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Rejects_unsuccessful_verification()
    {
        var v = Verifier("""{"success":false,"error-codes":["invalid-input-response"]}""");
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Rejects_missing_token()
    {
        var v = Verifier("""{"success":true,"score":0.9,"action":"register"}""");
        (await v.VerifyAsync(null, "register", null)).Should().BeFalse();
        (await v.VerifyAsync("", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Skips_verification_when_secret_not_configured_in_development()
    {
        var v = Verifier("unreachable", new Dictionary<string, string?>());
        (await v.VerifyAsync(null, "register", null)).Should().BeTrue();
    }

    [Fact]
    public async Task Fails_closed_when_secret_not_configured_in_production()
    {
        var v = Verifier("unreachable", new Dictionary<string, string?>(), envName: "Production");
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Rejects_on_http_failure()
    {
        var handler = new FakeHandler("", status: HttpStatusCode.BadGateway);
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RECAPTCHA_SECRET_KEY"] = "s" })
            .Build();
        var v = new RecaptchaVerifier(
            new HttpClient(handler), cfg, new FakeEnv("Development"),
            NullLogger<RecaptchaVerifier>.Instance);
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    [Fact]
    public async Task Respects_configured_min_score()
    {
        var v = Verifier("""{"success":true,"score":0.6,"action":"register"}""",
            new Dictionary<string, string?>
            {
                ["RECAPTCHA_SECRET_KEY"] = "s",
                ["RECAPTCHA_MIN_SCORE"] = "0.8",
            });
        (await v.VerifyAsync("tok", "register", null)).Should().BeFalse();
    }

    private sealed class FakeEnv(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "tests";
        public string ContentRootPath { get; set; } = "";
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private sealed class FakeHandler(string body, HttpStatusCode status = HttpStatusCode.OK) : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(status)
            {
                Content = JsonContent.Create(
                    System.Text.Json.JsonDocument.Parse(
                        string.IsNullOrEmpty(body) ? "{}" : body).RootElement),
            });
    }
}
