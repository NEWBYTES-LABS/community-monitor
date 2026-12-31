using AwesomeAssertions;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class ZoneSeederTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private IServiceScope _scope = null!;
    private AppDbContext _db = null!;

    public ZoneSeederTests(PostgisFixture fixture) => _fixture = fixture;

    public Task InitializeAsync()
    {
        _factory = new AuthApiFactory { ConnectionString = _fixture.ConnectionString };
        _scope = _factory.Services.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return Task.CompletedTask;
    }

    public async Task DisposeAsync()
    {
        _scope.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task SeedAsync_when_zones_already_exist_returns_immediately()
    {
        if (!await _db.Zones.AnyAsync())
        {
            var poly = new Polygon(new LinearRing([
                new Coordinate(0, 0),
                new Coordinate(0, 1),
                new Coordinate(1, 1),
                new Coordinate(1, 0),
                new Coordinate(0, 0),
            ]));
            _db.Zones.Add(new Zone { Name = "Existing Zone", Geom = new MultiPolygon([poly]) { SRID = 4326 } });
            await _db.SaveChangesAsync();
        }

        var countBefore = await _db.Zones.CountAsync();
        await ZoneSeeder.SeedAsync(_db, NullLogger.Instance);
        var countAfter = await _db.Zones.CountAsync();

        countAfter.Should().Be(countBefore);
    }

    [Fact]
    public async Task SeedAsync_when_file_does_not_exist_logs_warning_and_returns()
    {
        var path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "colonias.geojson");
        var tempPath = path + ".bak";

        // Remove all zones in a separate isolated check or context
        var moved = false;
        if (File.Exists(path))
        {
            File.Move(path, tempPath);
            moved = true;
        }

        try
        {
            // Create a test DbContext with no zones by using a transaction we rollback
            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Zones.ExecuteDeleteAsync();

            await ZoneSeeder.SeedAsync(_db, NullLogger.Instance);

            var count = await _db.Zones.CountAsync();
            count.Should().Be(0);

            await tx.RollbackAsync();
        }
        finally
        {
            if (moved && File.Exists(tempPath))
            {
                File.Move(tempPath, path);
            }
        }
    }

    [Fact]
    public async Task SeedAsync_with_explicit_custom_file_seeds_polygon_and_multipolygon()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cm-zones-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        var geoJsonPath = Path.Combine(tempDir, "zones.geojson");
        await File.WriteAllTextAsync(geoJsonPath, """
            {
              "type": "FeatureCollection",
              "features": [
                {
                  "type": "Feature",
                  "properties": { "Name": "Zone Alpha" },
                  "geometry": {
                    "type": "Polygon",
                    "coordinates": [[[0,0],[0,1],[1,1],[1,0],[0,0]]]
                  }
                },
                {
                  "type": "Feature",
                  "properties": { "Name": "Zone Beta" },
                  "geometry": {
                    "type": "MultiPolygon",
                    "coordinates": [[[[2,2],[2,3],[3,3],[3,2],[2,2]]]]
                  }
                },
                {
                  "type": "Feature",
                  "properties": { "Name": "Ignored Point" },
                  "geometry": { "type": "Point", "coordinates": [0,0] }
                }
              ]
            }
            """);
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Zones.ExecuteDeleteAsync();

            await ZoneSeeder.SeedAsync(_db, NullLogger.Instance, geoJsonPath, [tempDir]);

            var seeded = await _db.Zones.OrderBy(z => z.Name).ToListAsync();
            seeded.Should().HaveCount(2);
            seeded.Select(z => z.Name).Should().Equal("Zone Alpha", "Zone Beta");
            seeded.Should().OnlyContain(z => z.Geom.SRID == 4326);

            await tx.RollbackAsync();
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }

    [Fact]
    public async Task SeedAsync_rejects_disallowed_extension_outside_dir_and_missing_explicit_file()
    {
        var tempDir = Path.Combine(Path.GetTempPath(), $"cm-zones-{Guid.NewGuid():N}");
        Directory.CreateDirectory(tempDir);
        try
        {
            await using var tx = await _db.Database.BeginTransactionAsync();
            await _db.Zones.ExecuteDeleteAsync();

            var badExt = Path.Combine(tempDir, "zones.txt");
            var actBadExt = () => ZoneSeeder.SeedAsync(_db, NullLogger.Instance, badExt, [tempDir]);
            await actBadExt.Should().ThrowAsync<InvalidOperationException>();

            var outside = Path.Combine(Path.GetTempPath(), $"outside-{Guid.NewGuid():N}.geojson");
            var actOutside = () => ZoneSeeder.SeedAsync(_db, NullLogger.Instance, outside, [tempDir]);
            await actOutside.Should().ThrowAsync<UnauthorizedAccessException>();

            var missing = Path.Combine(tempDir, "missing.geojson");
            var actMissing = () => ZoneSeeder.SeedAsync(_db, NullLogger.Instance, missing, [tempDir]);
            await actMissing.Should().ThrowAsync<FileNotFoundException>();

            await tx.RollbackAsync();
        }
        finally
        {
            Directory.Delete(tempDir, recursive: true);
        }
    }
}
