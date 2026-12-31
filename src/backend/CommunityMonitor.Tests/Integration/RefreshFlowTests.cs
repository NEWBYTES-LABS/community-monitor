using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class RefreshFlowTests
{
    private readonly PostgisFixture _fixture;

    public RefreshFlowTests(PostgisFixture fixture) => _fixture = fixture;

    private AuthApiFactory NewFactory() =>
        new() { ConnectionString = _fixture.ConnectionString };

    private static async Task<(string Token, string Refresh)> RegisterAsync(HttpClient client)
    {
        var res = await client.PostAsJsonAsync("/api/auth/register", new
        {
            alias = $"rf-{Guid.NewGuid():N}"[..28],
            email = $"rf{Guid.NewGuid():N}@t.mx",
            password = "s3cure-pass",
            termsVersion = "v1",
            privacyVersion = "v1",
        });
        res.EnsureSuccessStatusCode();
        var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
        return (doc.GetProperty("token").GetString()!, doc.GetProperty("refreshToken").GetString()!);
    }

    private static Task<HttpResponseMessage> Refresh(HttpClient client, string token) =>
        client.PostAsJsonAsync("/api/auth/refresh", new { refreshToken = token });

    [Fact]
    public async Task Refresh_rotates_and_rejects_replay()
    {
        await using var factory = NewFactory();
        using var client = factory.CreateClient();
        var (_, refresh) = await RegisterAsync(client);

        var res = await Refresh(client, refresh);
        res.StatusCode.Should().Be(HttpStatusCode.OK);
        var doc = JsonDocument.Parse(await res.Content.ReadAsStringAsync()).RootElement;
        var rotated = doc.GetProperty("refreshToken").GetString()!;
        rotated.Should().NotBe(refresh);

        (await Refresh(client, refresh)).StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task Reuse_of_revoked_token_past_grace_kills_chain()
    {
        await using var factory = NewFactory();
        using var client = factory.CreateClient();
        var (_, refresh) = await RegisterAsync(client);

        var rotated = JsonDocument.Parse(await (await Refresh(client, refresh)).Content.ReadAsStringAsync())
            .RootElement.GetProperty("refreshToken").GetString()!;

        using var scope = factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var hash = RefreshTokenService.Hash(refresh);
        var stolen = await db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        stolen.RevokedAt = DateTimeOffset.UtcNow - TimeSpan.FromMinutes(5);
        await db.SaveChangesAsync();

        (await Refresh(client, refresh)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        (await Refresh(client, rotated)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Logout_revokes_refresh_token()
    {
        await using var factory = NewFactory();
        using var client = factory.CreateClient();
        var (_, refresh) = await RegisterAsync(client);

        (await client.PostAsJsonAsync("/api/auth/logout", new { refreshToken = refresh }))
            .StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await Refresh(client, refresh)).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Unknown_refresh_token_rejected()
    {
        await using var factory = NewFactory();
        using var client = factory.CreateClient();
        (await Refresh(client, "garbage")).StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }
}
