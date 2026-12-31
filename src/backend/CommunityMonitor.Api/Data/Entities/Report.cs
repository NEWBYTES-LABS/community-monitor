using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Api.Data.Entities;

public enum ReportStatus
{
    SOCIAL,
    AUTHORITY,
    RESOLVED,
}

public sealed class Report
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("user_id")]
    public Guid UserId { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("severity_option_id")]
    public int? SeverityOptionId { get; set; }

    [Column("geom")]
    public required Point Geom { get; set; }

    [Column("description")]
    public required string Description { get; set; }

    [Column("provider")]
    public string? Provider { get; set; }

    [Column("status")]
    public ReportStatus Status { get; set; } = ReportStatus.SOCIAL;

    [Column("authority_folio")]
    public string? AuthorityFolio { get; set; }

    [Column("is_public")]
    public bool IsPublic { get; set; }

    [Column("hidden_by_admin")]
    public bool HiddenByAdmin { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    [Column("updated_at")]
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    public User User { get; set; } = null!;
    public ReportCategory Category { get; set; } = null!;
    public SeverityOption? SeverityOption { get; set; }
    public List<ReportEvidence> Evidence { get; set; } = [];
    public List<ReportStatusHistory> StatusHistory { get; set; } = [];
    public List<ReportVote> Votes { get; set; } = [];
}
