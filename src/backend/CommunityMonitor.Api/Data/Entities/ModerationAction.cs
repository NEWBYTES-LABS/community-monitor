using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public enum ModerationTarget
{
    Report,
    User,
    SeverityOption,
}

public sealed class ModerationAction
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("target_type")]
    public ModerationTarget TargetType { get; set; }

    [Column("target_id")]
    public Guid TargetId { get; set; }

    [Column("action")]
    public required string Action { get; set; }

    [Column("admin_id")]
    public Guid AdminId { get; set; }

    [Column("reason")]
    public string? Reason { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
