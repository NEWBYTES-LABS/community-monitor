using System.Text.Json;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite.Geometries;

namespace CommunityMonitor.Api.Data;

public static class ZoneSeeder
{
    private const long MaxSeedFileBytes = 10 * 1024 * 1024;
    private sealed record ZoneFeatureProps(string? Name);

    public static async Task SeedAsync(
        AppDbContext db,
        ILogger logger,
        string? seedFilePath = null,
        IReadOnlyList<string>? allowedBaseDirectories = null)
    {
        if (await db.Zones.AnyAsync())
            return;

        string path;
        if (string.IsNullOrWhiteSpace(seedFilePath))
        {
            path = Path.Combine(AppContext.BaseDirectory, "Data", "Seed", "colonias.geojson");
            if (!File.Exists(path))
            {
                logger.LogWarning("Zone seed file not found at {Path}", path);
                return;
            }
        }
        else
        {
            path = ResolveValidatedSeedPath(seedFilePath, allowedBaseDirectories);
        }

        var geoJson = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        geoJson.Converters.Add(new NetTopologySuite.IO.Converters.GeoJsonConverterFactory());

        await using var stream = File.OpenRead(path);
        using var bounded = await ReadBoundedAsync(stream, path);
        using var doc = await JsonDocument.ParseAsync(bounded);
        var count = 0;
        foreach (var feature in doc.RootElement.GetProperty("features").EnumerateArray())
        {
            var name = feature.GetProperty("properties")
                .Deserialize<ZoneFeatureProps>(geoJson)?.Name;
            var geom = feature.GetProperty("geometry")
                .Deserialize<Geometry>(geoJson);
            if (string.IsNullOrWhiteSpace(name) || geom is null)
                continue;

            var multi = geom switch
            {
                MultiPolygon mp => mp,
                Polygon p => new MultiPolygon([p]) { SRID = 4326 },
                _ => null,
            };
            if (multi is null)
                continue;
            multi.SRID = 4326;
            db.Zones.Add(new Zone { Name = name, Geom = multi });
            count++;
        }

        await db.SaveChangesAsync();
        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Seeded {Count} zones", count);
        }
    }

    private static async Task<MemoryStream> ReadBoundedAsync(Stream stream, string path)
    {
        var buffer = new byte[81920];
        var result = new MemoryStream();
        long total = 0;
        int read;
        while ((read = await stream.ReadAsync(buffer)) > 0)
        {
            total += read;
            if (total > MaxSeedFileBytes)
            {
                await result.DisposeAsync();
                throw new InvalidOperationException(
                    $"Zone seed file '{path}' exceeds maximum allowed size of {MaxSeedFileBytes} bytes.");
            }
            await result.WriteAsync(buffer.AsMemory(0, read));
        }
        result.Position = 0;
        return result;
    }

    private static string ResolveCanonicalPath(string path)
    {
        const int maxLinkDepth = 40;
        var current = Path.GetFullPath(path);
        var seenLinks = 0;

        while (seenLinks < maxLinkDepth)
        {
            var root = Path.GetPathRoot(current);
            if (string.IsNullOrEmpty(root))
            {
                throw new UnauthorizedAccessException($"Zone seed path '{path}' must be rooted.");
            }

            var relative = current[root.Length..];
            var parts = relative.Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries);

            var built = root;
            var rewritten = false;

            for (var i = 0; i < parts.Length; i++)
            {
                built = Path.Combine(built, parts[i]);
                var linkInfo = new FileInfo(built);
                if (linkInfo.LinkTarget is null)
                    continue;

                var resolved = linkInfo.ResolveLinkTarget(returnFinalTarget: true)
                    ?? throw new UnauthorizedAccessException(
                        $"Unable to resolve symbolic link target for '{built}'.");
                var target = resolved.FullName;
                for (var j = i + 1; j < parts.Length; j++)
                {
                    target = Path.Combine(target, parts[j]);
                }
                current = Path.GetFullPath(target);
                seenLinks++;
                rewritten = true;
                break;
            }

            if (!rewritten)
                return Path.GetFullPath(built);
        }

        throw new InvalidOperationException($"Too many symbolic link redirects while resolving '{path}'.");
    }

    private static string ResolveValidatedSeedPath(
        string seedFilePath,
        IReadOnlyList<string>? allowedBaseDirectories)
    {
        var fullPath = ResolveCanonicalPath(seedFilePath.Trim());
        var extension = Path.GetExtension(fullPath);
        if (!extension.Equals(".geojson", StringComparison.OrdinalIgnoreCase)
            && !extension.Equals(".json", StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException(
                $"Zone seed file '{fullPath}' must have a .geojson or .json extension.");
        }

        var allowedBases = allowedBaseDirectories is { Count: > 0 }
            ? allowedBaseDirectories
            : [Path.Combine(AppContext.BaseDirectory, "Data")];
        var pathComparison = OperatingSystem.IsWindows()
            ? StringComparison.OrdinalIgnoreCase
            : StringComparison.Ordinal;
        var isAllowed = allowedBases.Any(baseDir =>
        {
            var normalizedBase = Path.TrimEndingDirectorySeparator(ResolveCanonicalPath(baseDir))
                + Path.DirectorySeparatorChar;
            return fullPath.StartsWith(normalizedBase, pathComparison);
        });
        if (!isAllowed)
        {
            throw new UnauthorizedAccessException(
                $"Zone seed file '{fullPath}' must reside within an allowed seed directory.");
        }

        if (!File.Exists(fullPath))
        {
            throw new FileNotFoundException($"Zone seed file not found at '{fullPath}'.", fullPath);
        }

        return fullPath;
    }
}
