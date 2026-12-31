using Testcontainers.PostgreSql;

namespace CommunityMonitor.Tests.Integration;

[CollectionDefinition("Postgis")]
public sealed class PostgisCollection : ICollectionFixture<PostgisFixture>;

public sealed class PostgisFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _container = new PostgreSqlBuilder("postgis/postgis:18-3.6")
        .WithDatabase("community_monitor")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public string ConnectionString => _container.GetConnectionString();

    public async Task InitializeAsync() => await _container.StartAsync();

    public async Task DisposeAsync() => await _container.DisposeAsync();
}
