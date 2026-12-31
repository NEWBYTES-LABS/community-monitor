using System.Net.Http.Headers;
using System.Text;

namespace CommunityMonitor.Api.Email;

public interface IEmailSender
{
    Task<bool> SendAsync(string to, string subject, string html, CancellationToken ct = default);
}

public sealed class MailgunEmailSender(
    HttpClient http,
    IConfiguration config,
    ILogger<MailgunEmailSender> logger) : IEmailSender
{
    public async Task<bool> SendAsync(string to, string subject, string html, CancellationToken ct = default)
    {
        var secret = config["MAILGUN_SECRET"];
        var domain = config["MAILGUN_DOMAIN"];
        if (string.IsNullOrWhiteSpace(secret) || string.IsNullOrWhiteSpace(domain))
        {
            logger.LogWarning("Mailgun not configured: set MAILGUN_SECRET and MAILGUN_DOMAIN");
            return false;
        }

        var endpoint = config["MAILGUN_ENDPOINT"] is { Length: > 0 } e ? e : "api.mailgun.net";
        var fromName = config["MAIL_FROM_NAME"];
        var fromAddress = config["MAIL_FROM_ADDRESS"] is { Length: > 0 } fa
            ? fa
            : $"notificaciones@{domain}";
        var replyTo = config["MAIL_REPLY_ADDRESS"];

        var from = string.IsNullOrWhiteSpace(fromName)
            ? fromAddress
            : $"\"{fromName.Replace("\"", "")}\" <{fromAddress}>";

        var fields = new List<KeyValuePair<string, string>>
        {
            new("from", from),
            new("to", to),
            new("subject", subject),
            new("html", html),
        };
        if (!string.IsNullOrWhiteSpace(replyTo))
            fields.Add(new("h:Reply-To", replyTo));

        using var request = new HttpRequestMessage(
            HttpMethod.Post, $"https://{endpoint}/v3/{domain}/messages");
        request.Headers.Authorization = new AuthenticationHeaderValue(
            "Basic", Convert.ToBase64String(Encoding.ASCII.GetBytes($"api:{secret}")));
        request.Content = new FormUrlEncodedContent(fields);

        using var response = await http.SendAsync(request, ct);
        if (response.IsSuccessStatusCode)
            return true;

        var body = await response.Content.ReadAsStringAsync(ct);
        logger.LogWarning("Mailgun send to {To} failed: {Status} {Body}",
            to, (int)response.StatusCode, body);
        return false;
    }
}
