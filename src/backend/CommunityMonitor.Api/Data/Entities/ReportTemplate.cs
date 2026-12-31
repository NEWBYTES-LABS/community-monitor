using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class ReportTemplate
{
    [Column("id")]
    public int Id { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("key")]
    public required string Key { get; set; }

    [Column("title_i18n_json")]
    public required string TitleI18n { get; set; }

    [Column("description_i18n_json")]
    public required string DescriptionI18n { get; set; }

    [Column("severity_option_id")]
    public int? SeverityOptionId { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    public ReportCategory Category { get; set; } = null!;

    public SeverityOption? SeverityOption { get; set; }
}
