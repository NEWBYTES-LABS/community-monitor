using System.Net.Http.Headers;
using System.Net.Http.Json;

namespace CommunityMonitor.Api.Auth;

public interface IOtpSender
{
    Task<bool> SendCodeAsync(string phone, string code, CancellationToken ct = default);
}

public sealed class WhatsAppOtpSender(
    HttpClient http,
    IConfiguration config,
    ILogger<WhatsAppOtpSender> logger) : IOtpSender
{
    public async Task<bool> SendCodeAsync(string phone, string code, CancellationToken ct = default)
    {
        var token = config["WHATSAPP_ACCESS_TOKEN"];
        var phoneNumberId = config["WHATSAPP_PHONE_NUMBER_ID"];
        var template = config["WHATSAPP_TEMPLATE_NAME"];
        if (string.IsNullOrWhiteSpace(token) || string.IsNullOrWhiteSpace(phoneNumberId)
            || string.IsNullOrWhiteSpace(template))
        {
            logger.LogWarning(
                "WhatsApp OTP not configured: set WHATSAPP_ACCESS_TOKEN, " +
                "WHATSAPP_PHONE_NUMBER_ID and WHATSAPP_TEMPLATE_NAME");
            return false;
        }

        var version = config["WHATSAPP_API_VERSION"] is { Length: > 0 } v ? v : "v26.0";
        var language = config["WHATSAPP_TEMPLATE_LANGUAGE"] is { Length: > 0 } l ? l : "es_MX";
        var otpButton = config.GetValue("WHATSAPP_TEMPLATE_OTP_BUTTON", true);

        var components = new List<object>
        {
            new { type = "body", parameters = new[] { new { type = "text", text = code } } },
        };
        if (otpButton)
        {
            components.Add(new
            {
                type = "button",
                sub_type = "url",
                index = "0",
                parameters = new[] { new { type = "text", text = code } },
            });
        }

        var payload = new
        {
            messaging_product = "whatsapp",
            to = phone,
            type = "template",
            template = new
            {
                name = template,
                language = new { code = language },
                components,
            },
        };

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"https://graph.facebook.com/{version}/{phoneNumberId}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Content = JsonContent.Create(payload);

        using var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        logger.LogWarning("WhatsApp OTP send failed: {Status} {Body}",
            (int)response.StatusCode, body.Length > 200 ? body[..200] : body);
        return false;
    }
}
