using System.ComponentModel.DataAnnotations;
using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Configuration;
using Microsoft.Extensions.Configuration;

namespace CommunityMonitor.Tests.Unit;

public sealed class AppOptionsValidationTests
{
    private static AppOptions CreateValidOptions() => new()
    {
        DbConnectionString = "Host=localhost;Database=test",
        AwsS3BucketName = "bucket",
        JwtSecret = new string('a', 32),
        RateLimitPerHour = 60,
        ReportsPerDay = 10,
        ReportsPerDayPerPhone = 25,
        ReportDuplicateRadiusMeters = 100,
        ServiceAreaMinLat = -90,
        ServiceAreaMaxLat = 90,
        ServiceAreaMinLng = -180,
        ServiceAreaMaxLng = 180,
    };

    [Fact]
    public void AppOptions_accepts_global_default_bounds()
    {
        var opts = CreateValidOptions();
        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(opts, new ValidationContext(opts), results, true);

        valid.Should().BeTrue();
        results.Should().BeEmpty();
    }

    [Theory]
    [InlineData(-91, 90, -180, 180)]
    [InlineData(-90, 91, -180, 180)]
    [InlineData(-90, 90, -181, 180)]
    [InlineData(-90, 90, -180, 181)]
    [InlineData(25, 25, -180, 180)]
    [InlineData(30, 20, -180, 180)]
    [InlineData(-90, 90, 10, 10)]
    [InlineData(-90, 90, 20, 10)]
    public void AppOptions_rejects_out_of_range_or_unordered_service_area_bounds(
        double minLat, double maxLat, double minLng, double maxLng)
    {
        var opts = CreateValidOptions();
        opts.ServiceAreaMinLat = minLat;
        opts.ServiceAreaMaxLat = maxLat;
        opts.ServiceAreaMinLng = minLng;
        opts.ServiceAreaMaxLng = maxLng;

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(opts, new ValidationContext(opts), results, true);

        valid.Should().BeFalse();
        results.Should().NotBeEmpty();
    }

    [Theory]
    [InlineData(0, 10, 25, 100)]
    [InlineData(100_001, 10, 25, 100)]
    [InlineData(60, 0, 25, 100)]
    [InlineData(60, 10_001, 25, 100)]
    [InlineData(60, 10, 0, 100)]
    [InlineData(60, 10, 100_001, 100)]
    [InlineData(60, 10, 25, -1)]
    [InlineData(60, 10, 25, 100_001)]
    public void AppOptions_rejects_out_of_range_operational_limits(
        int rateLimit, int reportsPerDay, int reportsPerPhone, double duplicateRadius)
    {
        var opts = CreateValidOptions();
        opts.RateLimitPerHour = rateLimit;
        opts.ReportsPerDay = reportsPerDay;
        opts.ReportsPerDayPerPhone = reportsPerPhone;
        opts.ReportDuplicateRadiusMeters = duplicateRadius;

        var results = new List<ValidationResult>();
        var valid = Validator.TryValidateObject(opts, new ValidationContext(opts), results, true);

        valid.Should().BeFalse();
        results.Should().NotBeEmpty();
    }

    [Fact]
    public void ResolveEmailBranding_uses_defaults_and_ignores_whitespace()
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["APP_NAME"] = "   ",
                ["APP_COMPANY"] = "  ",
                ["APP_PRIMARY_COLOR"] = "  ",
                ["VITE_THEME_PRIMARY_COLOR"] = "  #1234ab  ",
            })
            .Build();

        var (appName, appCompany, primaryColor) = AuthEndpoints.ResolveEmailBranding(cfg);

        appName.Should().Be("Community Monitor");
        appCompany.Should().BeNull();
        primaryColor.Should().Be("#1234ab");
    }

    [Fact]
    public void ResolveEmailBranding_prefers_app_primary_color_over_vite_theme_color()
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["APP_NAME"] = "  Civic Monitor  ",
                ["APP_COMPANY"] = "  City Org  ",
                ["APP_PRIMARY_COLOR"] = " #abcdef ",
                ["VITE_THEME_PRIMARY_COLOR"] = "#1234ab",
            })
            .Build();

        var (appName, appCompany, primaryColor) = AuthEndpoints.ResolveEmailBranding(cfg);

        appName.Should().Be("Civic Monitor");
        appCompany.Should().Be("City Org");
        primaryColor.Should().Be("#abcdef");
    }

    [Theory]
    [InlineData("https://app.example.org/", "https://app.example.org")]
    [InlineData("http://localhost:5173", "http://localhost:5173")]
    [InlineData("javascript:alert(1)", "http://localhost:5173")]
    [InlineData("ftp://example.org", "http://localhost:5173")]
    [InlineData("https://user:pass@example.org", "http://localhost:5173")]
    [InlineData("https://@example.org", "http://localhost:5173")]
    [InlineData("https://example.org/?a=1", "http://localhost:5173")]
    [InlineData("https://example.org/#frag", "http://localhost:5173")]
    public void AppBaseUrl_validates_scheme_and_rejects_userinfo_query_fragment(
        string configuredUrl, string expected)
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["APP_BASE_URL"] = configuredUrl })
            .Build();

        AuthEndpoints.AppBaseUrl(cfg).Should().Be(expected);
    }

    [Theory]
    [InlineData("monitor.example.org", "https://monitor.example.org")]
    [InlineData("::1", "https://[::1]")]
    [InlineData("[::1]", "https://[::1]")]
    [InlineData("2001:db8::1", "https://[2001:db8::1]")]
    [InlineData("evil.com@good.com", "http://localhost:5173")]
    [InlineData("example.org/path", "http://localhost:5173")]
    [InlineData("example.org?q=1", "http://localhost:5173")]
    public void AppBaseUrl_validates_web_domain_hostname_and_brackets_ipv6(string domain, string expected)
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["WEB_DOMAIN"] = domain })
            .Build();

        AuthEndpoints.AppBaseUrl(cfg).Should().Be(expected);
    }

    [Fact]
    public void AppBaseUrl_falls_back_to_web_domain_when_app_base_url_is_invalid()
    {
        var cfg = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["APP_BASE_URL"] = "https://example.org?bad=1",
                ["WEB_DOMAIN"] = "civic.example.org",
            })
            .Build();

        AuthEndpoints.AppBaseUrl(cfg).Should().Be("https://civic.example.org");
    }
}
