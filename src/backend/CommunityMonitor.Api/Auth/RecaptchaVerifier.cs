using System.Net.Http.Json;
using System.Text.Json.Serialization;

namespace CommunityMonitor.Api.Auth;

public interface IRecaptchaVerifier
{
    Task<bool> VerifyAsync(string? token, string action, string? remoteIp, CancellationToken ct = default);
}

public sealed class RecaptchaVerifier(
    HttpClient http,
    IConfiguration config,
    IHostEnvironment env,
    ILogger<RecaptchaVerifier> logger) : IRecaptchaVerifier
{
    public async Task<bool> VerifyAsync(
        string? token, string action, string? remoteIp, CancellationToken ct = default)
    {
        var secret = config["RECAPTCHA_SECRET_KEY"];
        if (string.IsNullOrWhiteSpace(secret))
            return HandleMissingSecret();

        if (string.IsNullOrWhiteSpace(token))
            return false;

        var minScore = config.GetValue("RECAPTCHA_MIN_SCORE", 0.5);
        var verifyUri = BuildVerifyUri();

        try
        {
            using var response = await http.PostAsync(
                verifyUri,
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = secret,
                    ["response"] = token,
                    ["remoteip"] = remoteIp ?? string.Empty,
                }),
                ct);

            var result = await response.Content.ReadFromJsonAsync<SiteVerifyResponse>(ct);
            return ValidateResponse(result, action, minScore);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogWarning(ex, "reCAPTCHA siteverify failed");
            return false;
        }
    }

    private bool HandleMissingSecret()
    {
        if (!env.IsDevelopment())
        {
            logger.LogError("RECAPTCHA_SECRET_KEY not configured, rejecting request (fail closed)");
            return false;
        }
        logger.LogWarning("reCAPTCHA not configured: set RECAPTCHA_SECRET_KEY (verification skipped)");
        return true;
    }

    private Uri BuildVerifyUri()
    {
        var configuredUrl = config["RECAPTCHA_VERIFY_URL"];
        return !string.IsNullOrEmpty(configuredUrl)
            ? new Uri(configuredUrl)
            : new UriBuilder(Uri.UriSchemeHttps, config["RECAPTCHA_HOST"] ?? "www.google.com")
            {
                Path = "/recaptcha/api/siteverify",
            }.Uri;
    }

    private bool ValidateResponse(SiteVerifyResponse? result, string action, double minScore)
    {
        if (result is null)
            return false;

        if (!result.Success)
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("reCAPTCHA rejected: {Errors}", string.Join(',', result.ErrorCodes ?? []));
            return false;
        }

        if (!string.Equals(result.Action, action, StringComparison.Ordinal))
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("reCAPTCHA action mismatch: expected {Expected}, got {Actual}", action, result.Action);
            return false;
        }

        if (result.Score < minScore)
        {
            if (logger.IsEnabled(LogLevel.Information))
                logger.LogInformation("reCAPTCHA low score: {Score} < {Min} for action {Action}", result.Score, minScore, action);
            return false;
        }

        return true;
    }

    private sealed class SiteVerifyResponse
    {
        [JsonPropertyName("success")]
        public bool Success { get; set; }

        [JsonPropertyName("score")]
        public double Score { get; set; }

        [JsonPropertyName("action")]
        public string? Action { get; set; }

        [JsonPropertyName("error-codes")]
        public string[]? ErrorCodes { get; set; }
    }
}
