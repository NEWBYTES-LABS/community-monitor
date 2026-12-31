using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public enum VoteKind
{
    CONFIRM,
    DENY,
}

public sealed class ReportVote
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("report_id")]
    public Guid ReportId { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("vote")]
    public VoteKind Vote { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public Report Report { get; set; } = null!;
    public User User { get; set; } = null!;
}
