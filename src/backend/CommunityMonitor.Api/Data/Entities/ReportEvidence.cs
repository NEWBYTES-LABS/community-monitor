using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public enum EvidenceKind
{
    PHOTO,
    AUTHORITY_DOC,
}

public sealed class ReportEvidence
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("report_id")]
    public Guid ReportId { get; set; }

    [Column("s3_key")]
    public required string S3Key { get; set; }

    [Column("kind")]
    public EvidenceKind Kind { get; set; }

    [Column("content_type")]
    public required string ContentType { get; set; }

    [Column("uploaded_at")]
    public DateTimeOffset UploadedAt { get; set; } = DateTimeOffset.UtcNow;

    public Report Report { get; set; } = null!;
}
