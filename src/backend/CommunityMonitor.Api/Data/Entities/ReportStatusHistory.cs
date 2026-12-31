using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class ReportStatusHistory
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("report_id")]
    public Guid ReportId { get; set; }

    [Column("from_status")]
    public ReportStatus? FromStatus { get; set; }

    [Column("to_status")]
    public ReportStatus ToStatus { get; set; }

    [Column("actor_user_id")]
    public Guid ActorUserId { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Report Report { get; set; } = null!;
}
