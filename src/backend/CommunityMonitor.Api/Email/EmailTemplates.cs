using System.Net;
using System.Text.RegularExpressions;

namespace CommunityMonitor.Api.Email;

public static partial class EmailTemplates
{
    private const string DefaultPrimaryColor = "#8c52ff";

    [GeneratedRegex(@"^#[0-9a-fA-F]{6}\z", RegexOptions.None, matchTimeoutMilliseconds: 500)]
    private static partial Regex HexColorRegex();

    private static string E(string? value) => WebUtility.HtmlEncode(value ?? "");

    private static string SafeColor(string? primaryColor) =>
        !string.IsNullOrWhiteSpace(primaryColor) && HexColorRegex().IsMatch(primaryColor.Trim())
            ? primaryColor.Trim()
            : DefaultPrimaryColor;

    private static string SafeHref(string? href)
    {
        if (!string.IsNullOrWhiteSpace(href)
            && Uri.TryCreate(href.Trim(), UriKind.Absolute, out var uri)
            && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
        {
            return uri.AbsoluteUri;
        }
        return "#";
    }

    private static string SanitizeSubject(string value) =>
        value.Replace("\r", "", StringComparison.Ordinal)
            .Replace("\n", "", StringComparison.Ordinal)
            .Trim();

    private static string Wrap(
        string preheader,
        string heading,
        string bodyHtml,
        string appName,
        string? appCompany = null)
    {
        var footerText = string.IsNullOrWhiteSpace(appCompany)
            ? E(appName)
            : $"{E(appName)} · {E(appCompany.Trim())}";

        return $"""
            <!doctype html>
            <html lang="es">
            <body style="margin:0;padding:0;background:#f7f7f5;font-family:'Ubuntu',system-ui,-apple-system,'Segoe UI',Roboto,sans-serif;color:#1c1c1a;">
              <span style="display:none;max-height:0;overflow:hidden;">{E(preheader)}</span>
              <div style="max-width:32rem;margin:0 auto;padding:1.5rem 1rem;">
                <div style="background:#ffffff;border:1px solid #dcdcd8;border-radius:6px;overflow:hidden;">
                  <div style="padding:1rem 1.5rem;border-bottom:1px solid #dcdcd8;">
                    <span style="color:#1c1c1a;font-size:1.1rem;font-weight:600;letter-spacing:-0.02em;">{E(appName)}</span>
                  </div>
                  <div style="padding:1.5rem;">
                    <h1 style="margin:0 0 1rem;font-size:1.25rem;font-weight:700;letter-spacing:-0.02em;color:#1c1c1a;">{heading}</h1>
                    {bodyHtml}
                  </div>
                </div>
                <p style="margin:1rem 0 0;text-align:center;font-size:0.78rem;color:#5f6368;">
                  {footerText}
                </p>
              </div>
            </body>
            </html>
            """;
    }

    private static string Button(string href, string label, string? primaryColor = null) => $"""
        <p style="margin:1.25rem 0;">
          <a href="{E(SafeHref(href))}" style="display:inline-block;background:{SafeColor(primaryColor)};color:#ffffff;text-decoration:none;font-size:0.92rem;font-weight:500;padding:0.65rem 1.25rem;border-radius:6px;">{E(label)}</a>
        </p>
        """;

    private static string P(string innerHtml) =>
        $"""<p style="margin:0 0 0.9rem;font-size:0.95rem;line-height:1.55;color:#1c1c1a;">{innerHtml}</p>""";

    private static string Callout(string innerHtml) =>
        $"""<p style="margin:0 0 0.9rem;padding:0.65rem 0.8rem;border:1px solid #dcdcd8;border-radius:4px;background:#efefec;font-size:0.85rem;line-height:1.5;color:#1c1c1a;">{innerHtml}</p>""";

    private static string Muted(string innerHtml) =>
        $"""<p style="margin:0.9rem 0 0;font-size:0.8rem;line-height:1.5;color:#5f6368;">{innerHtml}</p>""";

    public static (string Subject, string Html) Welcome(
        string alias,
        string appName,
        string appUrl,
        string? appCompany = null,
        string? primaryColor = null)
    {
        var body = P($"Hola <strong>{E(alias)}</strong>,")
            + P($"tu cuenta en <strong>{E(appName)}</strong> quedó lista. Desde ahora puedes reportar fallas de agua, luz, calles, internet y animales en tu zona, y seguir su avance hasta que se resuelvan.")
            + Callout("Los reportes son anónimos: el mapa público nunca muestra tu identidad.")
            + Button(appUrl, "Explorar el mapa", primaryColor)
            + Muted("Si no creaste esta cuenta, puedes ignorar este correo.");
        return ($"Bienvenido a {SanitizeSubject(appName)}", Wrap($"Tu cuenta en {appName} está lista", "¡Bienvenido!", body, appName, appCompany));
    }

    public static (string Subject, string Html) PasswordReset(
        string alias,
        string resetUrl,
        int ttlMinutes,
        string appName,
        string? appCompany = null,
        string? primaryColor = null)
    {
        var color = SafeColor(primaryColor);
        var safeResetUrl = SafeHref(resetUrl);
        var body = P($"Hola <strong>{E(alias)}</strong>,")
            + P($"recibimos una solicitud para restablecer la contraseña de tu cuenta en <strong>{E(appName)}</strong>.")
            + Button(safeResetUrl, "Restablecer contraseña", color)
            + P($"Este enlace vence en {ttlMinutes} minutos. Si no funciona el botón, copia y pega esta dirección en tu navegador:")
            + Muted($"""<a href="{E(safeResetUrl)}" style="color:{color};word-break:break-all;">{E(safeResetUrl)}</a>""")
            + Muted("Si no solicitaste este cambio, ignora este correo. Tu contraseña actual sigue siendo válida.");
        return ($"Restablece tu contraseña - {SanitizeSubject(appName)}",
            Wrap($"Enlace para restablecer tu contraseña ({appName})", "Restablecer contraseña", body, appName, appCompany));
    }
}
