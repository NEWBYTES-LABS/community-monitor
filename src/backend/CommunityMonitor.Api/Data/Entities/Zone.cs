using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Api.Data.Entities;

public sealed class Zone
{
    [Column("id")]
    public int Id { get; set; }

    [Column("name")]
    public required string Name { get; set; }

    [Column("geom")]
    public required MultiPolygon Geom { get; set; }
}
