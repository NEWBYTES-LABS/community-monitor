using AwesomeAssertions;
using CommunityMonitor.Api.Domain;

namespace CommunityMonitor.Tests.Unit;

public sealed class UserLevelTests
{

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 1)]
    [InlineData(5, 1)]
    [InlineData(6, 2)]
    [InlineData(20, 2)]
    [InlineData(21, 3)]
    [InlineData(100, 3)]
    public void Boundaries_map_to_expected_level(int count, int expected)
    {
        UserLevel.Compute(count).Should().Be(expected);
    }

    [Fact]
    public void TrustWeight_and_StatusFactor_branches()
    {
        CommunityMonitor.Api.Reports.ReportEndpoints.TrustWeight(3).Should().Be(2.0);
        CommunityMonitor.Api.Reports.ReportEndpoints.TrustWeight(4).Should().Be(2.0);
        CommunityMonitor.Api.Reports.ReportEndpoints.TrustWeight(2).Should().Be(1.5);
        CommunityMonitor.Api.Reports.ReportEndpoints.TrustWeight(1).Should().Be(1.0);
        CommunityMonitor.Api.Reports.ReportEndpoints.TrustWeight(0).Should().Be(1.0);

        CommunityMonitor.Api.Reports.ReportEndpoints.StatusFactor(CommunityMonitor.Api.Data.Entities.ReportStatus.RESOLVED).Should().Be(0.0);
        CommunityMonitor.Api.Reports.ReportEndpoints.StatusFactor(CommunityMonitor.Api.Data.Entities.ReportStatus.AUTHORITY).Should().Be(1.5);
        CommunityMonitor.Api.Reports.ReportEndpoints.StatusFactor(CommunityMonitor.Api.Data.Entities.ReportStatus.SOCIAL).Should().Be(1.0);
    }
}
