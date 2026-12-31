using System.ComponentModel.DataAnnotations;

namespace CommunityMonitor.Api.Configuration;

public sealed class AppOptions : IValidatableObject
{
    [Required]
    public string? DbConnectionString { get; set; }

    [Required]
    public string? AwsS3BucketName { get; set; }

    [Required]
    [MinLength(32)]
    public string? JwtSecret { get; set; }

    [Range(1, 100_000)]
    public int RateLimitPerHour { get; set; }

    [Range(1, 10_000)]
    public int ReportsPerDay { get; set; }

    [Range(1, 100_000)]
    public int ReportsPerDayPerPhone { get; set; }

    [Range(0, 100_000)]
    public double ReportDuplicateRadiusMeters { get; set; }

    [Range(-90, 90)]
    public double ServiceAreaMinLat { get; set; }

    [Range(-90, 90)]
    public double ServiceAreaMaxLat { get; set; }

    [Range(-180, 180)]
    public double ServiceAreaMinLng { get; set; }

    [Range(-180, 180)]
    public double ServiceAreaMaxLng { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ServiceAreaMinLat >= ServiceAreaMaxLat)
        {
            yield return new ValidationResult(
                "ServiceAreaMinLat must be strictly less than ServiceAreaMaxLat.",
                [nameof(ServiceAreaMinLat), nameof(ServiceAreaMaxLat)]);
        }
        if (ServiceAreaMinLng >= ServiceAreaMaxLng)
        {
            yield return new ValidationResult(
                "ServiceAreaMinLng must be strictly less than ServiceAreaMaxLng.",
                [nameof(ServiceAreaMinLng), nameof(ServiceAreaMaxLng)]);
        }
    }
}
