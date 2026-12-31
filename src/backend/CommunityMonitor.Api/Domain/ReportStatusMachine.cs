using CommunityMonitor.Api.Data.Entities;

namespace CommunityMonitor.Api.Domain;

public static class ReportStatusMachine
{
    public static bool CanTransition(ReportStatus from, ReportStatus to) => (from, to) switch
    {
        (ReportStatus.SOCIAL, ReportStatus.AUTHORITY) => true,
        (ReportStatus.SOCIAL, ReportStatus.RESOLVED) => true,
        (ReportStatus.AUTHORITY, ReportStatus.RESOLVED) => true,
        _ => false,
    };

    public static ReportStatusHistory? TryTransition(Report report, ReportStatus to, Guid actorId)
    {
        if (!CanTransition(report.Status, to))
            return null;

        var history = new ReportStatusHistory
        {
            Id = Guid.NewGuid(),
            ReportId = report.Id,
            FromStatus = report.Status,
            ToStatus = to,
            ActorUserId = actorId,
        };
        report.Status = to;
        report.UpdatedAt = DateTimeOffset.UtcNow;
        return history;
    }
}
