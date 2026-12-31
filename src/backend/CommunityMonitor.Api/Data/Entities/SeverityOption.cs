using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class SeverityOption
{
    [Column("id")]
    public int Id { get; set; }

    [Column("category_id")]
    public int CategoryId { get; set; }

    [Column("key")]
    public required string Key { get; set; }

    [Column("name_i18n_json")]
    public required string NameI18n { get; set; }

    [Column("sort_order")]
    public int SortOrder { get; set; }

    public ReportCategory Category { get; set; } = null!;
}
