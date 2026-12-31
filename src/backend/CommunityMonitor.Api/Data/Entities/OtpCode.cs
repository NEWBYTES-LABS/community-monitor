using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class OtpCode
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("phone")]
    public required string Phone { get; set; }

    [Column("code_hash")]
    public required string CodeHash { get; set; }

    [Column("expires_at")]
    public DateTimeOffset ExpiresAt { get; set; }

    [Column("consumed_at")]
    public DateTimeOffset? ConsumedAt { get; set; }

    [Column("attempts")]
    public int Attempts { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
