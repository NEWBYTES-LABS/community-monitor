using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class Consent
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("doc_key")]
    public required string DocKey { get; set; }

    [Column("version")]
    public required string Version { get; set; }

    [Column("accepted_at")]
    public DateTimeOffset AcceptedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
}
