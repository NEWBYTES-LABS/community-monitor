using AwesomeAssertions;
using CommunityMonitor.Api.Data.Entities;
using CommunityMonitor.Api.Domain;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Tests.Unit;

public sealed class ReportStatusMachineTests
{
    private static Report NewReport(ReportStatus status) => new()
    {
        Id = Guid.NewGuid(),
        UserId = Guid.NewGuid(),
        CategoryId = 1,
        Geom = new Point(0, 0),
        Description = "x",
        Status = status,
    };

    [Theory]
    [InlineData(ReportStatus.SOCIAL, ReportStatus.AUTHORITY)]
    [InlineData(ReportStatus.SOCIAL, ReportStatus.RESOLVED)]
    [InlineData(ReportStatus.AUTHORITY, ReportStatus.RESOLVED)]
    public void Valid_transitions_accepted(ReportStatus from, ReportStatus to)
    {
        ReportStatusMachine.CanTransition(from, to).Should().BeTrue();
    }

    [Theory]
    [InlineData(ReportStatus.AUTHORITY, ReportStatus.SOCIAL)]
    [InlineData(ReportStatus.RESOLVED, ReportStatus.SOCIAL)]
    [InlineData(ReportStatus.RESOLVED, ReportStatus.AUTHORITY)]
    [InlineData(ReportStatus.SOCIAL, ReportStatus.SOCIAL)]
    [InlineData(ReportStatus.AUTHORITY, ReportStatus.AUTHORITY)]
    public void Invalid_transitions_rejected(ReportStatus from, ReportStatus to)
    {
        ReportStatusMachine.CanTransition(from, to).Should().BeFalse();
    }

    [Fact]
    public void TryTransition_returns_history_and_updates_status()
    {
        var report = NewReport(ReportStatus.SOCIAL);
        var actor = Guid.NewGuid();

        var history = ReportStatusMachine.TryTransition(report, ReportStatus.AUTHORITY, actor);

        report.Status.Should().Be(ReportStatus.AUTHORITY);
        history.Should().NotBeNull().And.Match<ReportStatusHistory>(h =>
            h.FromStatus == ReportStatus.SOCIAL &&
            h.ToStatus == ReportStatus.AUTHORITY &&
            h.ActorUserId == actor &&
            h.ReportId == report.Id);
    }

    [Fact]
    public void TryTransition_rejected_leaves_report_untouched()
    {
        var report = NewReport(ReportStatus.RESOLVED);
        ReportStatusMachine.TryTransition(report, ReportStatus.SOCIAL, Guid.NewGuid()).Should().BeNull();
        report.Status.Should().Be(ReportStatus.RESOLVED);
    }
}
