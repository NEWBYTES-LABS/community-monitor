using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class ReportCategory
{
    [Column("id")]
    public int Id { get; set; }

    [Column("key")]
    public required string Key { get; set; }

    [Column("name_i18n_json")]
    public required string NameI18n { get; set; }
}
