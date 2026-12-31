using System.ComponentModel.DataAnnotations;
using CommunityMonitor.Api.Configuration;

namespace CommunityMonitor.Tests;

public class AppOptionsTests
{
    private static List<ValidationResult> Validate(AppOptions options)
    {
        var results = new List<ValidationResult>();
        Validator.TryValidateObject(options, new ValidationContext(options), results, true);
        return results;
    }

    [Fact]
    public void Missing_required_values_fail_validation()
    {
        var results = Validate(new AppOptions());
        Assert.NotEmpty(results);
    }

    [Fact]
    public void Short_jwt_secret_fails_validation()
    {
        var results = Validate(new AppOptions
        {
            DbConnectionString = "Host=db;Database=x",
            AwsS3BucketName = "bucket",
            JwtSecret = "short",
            RateLimitPerHour = 60,
        });
        Assert.Contains(results, r => r.MemberNames.Contains(nameof(AppOptions.JwtSecret)));
    }
}
