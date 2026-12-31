using AwesomeAssertions;
using CommunityMonitor.Api.Email;

namespace CommunityMonitor.Tests.Unit;

public sealed class EmailTemplatesTests
{
    [Fact]
    public void Welcome_uses_app_name_in_subject()
    {
        var (subject, _) = EmailTemplates.Welcome("alex", "Civic Map", "https://example.org");
        subject.Should().Be("Bienvenido a Civic Map");
    }

    [Fact]
    public void Welcome_omits_company_separator_when_company_is_missing_or_whitespace()
    {
        var (_, htmlMissing) = EmailTemplates.Welcome("alex", "Civic Map", "https://example.org");
        var (_, htmlWhitespace) = EmailTemplates.Welcome("alex", "Civic Map", "https://example.org", "   ");

        htmlMissing.Should().Contain("Civic Map");
        htmlMissing.Should().NotContain("Civic Map · ");
        htmlMissing.Should().NotContain("NEWBYTES LABS");
        htmlWhitespace.Should().NotContain("Civic Map · ");
    }

    [Fact]
    public void Welcome_includes_trimmed_escaped_company_and_valid_primary_color()
    {
        var (_, html) = EmailTemplates.Welcome(
            "alex",
            "Civic Map",
            "https://example.org",
            "  City <Ops>  ",
            " #ABCDEF ");

        html.Should().Contain("Civic Map · City &lt;Ops&gt;");
        html.Should().Contain("background:#ABCDEF;");
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#fff")]
    [InlineData("#123456ff")]
    [InlineData("123456")]
    [InlineData("#gggggg")]
    [InlineData("#123456\n#000000")]
    [InlineData("#123456;background:url(evil)")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void Welcome_falls_back_to_default_color_when_color_is_invalid(string? invalidColor)
    {
        var (_, html) = EmailTemplates.Welcome(
            "alex",
            "Civic Map",
            "https://example.org",
            "City Ops",
            invalidColor);

        html.Should().Contain("background:#8c52ff;");
    }

    [Theory]
    [InlineData("red")]
    [InlineData("#fff")]
    [InlineData("#123456ff")]
    [InlineData("123456")]
    [InlineData("#gggggg")]
    [InlineData("#123456;background:url(evil)")]
    [InlineData("javascript:alert(1)")]
    [InlineData("")]
    [InlineData(null)]
    public void PasswordReset_falls_back_to_default_color_when_color_is_invalid(string? invalidColor)
    {
        var (subject, html) = EmailTemplates.PasswordReset(
            "alex",
            "https://example.org/reset-password#tok",
            30,
            "Civic Map",
            "City Ops",
            invalidColor);

        subject.Should().Be("Restablece tu contraseña - Civic Map");
        html.Should().Contain("background:#8c52ff;");
        html.Should().Contain("color:#8c52ff;");
        html.Should().Contain("Civic Map · City Ops");
        html.Should().Contain("30 minutos");
    }

    [Fact]
    public void PasswordReset_applies_valid_primary_color_and_omits_missing_company_separator()
    {
        var (_, html) = EmailTemplates.PasswordReset(
            "alex",
            "https://example.org/reset-password#tok",
            45,
            "Civic Map",
            null,
            "#1234ab");

        html.Should().Contain("background:#1234ab;");
        html.Should().Contain("color:#1234ab;");
        html.Should().NotContain("Civic Map · ");
        html.Should().Contain("45 minutos");
    }

    [Fact]
    public void Templates_escape_html_and_reject_unsafe_href_schemes()
    {
        var (welcomeSubject, welcomeHtml) = EmailTemplates.Welcome(
            "<script>alert(1)</script>",
            "Civic\r\nMap <Test>",
            "javascript:alert(1)");
        var (resetSubject, resetHtml) = EmailTemplates.PasswordReset(
            "<b>bob</b>",
            "data:text/html,<script>",
            15,
            "Civic\nMap");

        welcomeSubject.Should().NotContain("\r").And.NotContain("\n");
        resetSubject.Should().NotContain("\r").And.NotContain("\n");
        welcomeHtml.Should().Contain("&lt;script&gt;alert(1)&lt;/script&gt;");
        welcomeHtml.Should().Contain("Civic\r\nMap &lt;Test&gt;");
        welcomeHtml.Should().Contain("href=\"#\"");
        welcomeHtml.Should().NotContain("javascript:");
        resetHtml.Should().Contain("&lt;b&gt;bob&lt;/b&gt;");
        resetHtml.Should().Contain("href=\"#\"");
        resetHtml.Should().NotContain("data:text/html");
    }
}
