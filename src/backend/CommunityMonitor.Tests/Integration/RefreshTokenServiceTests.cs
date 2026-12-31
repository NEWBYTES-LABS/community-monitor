using AwesomeAssertions;
using CommunityMonitor.Api.Auth;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace CommunityMonitor.Tests.Integration;

[Collection("Postgis")]
[Trait("Category", "Integration")]
public sealed class RefreshTokenServiceTests : IAsyncLifetime
{
    private readonly PostgisFixture _fixture;
    private AuthApiFactory _factory = null!;
    private IServiceScope _scope = null!;
    private AppDbContext _db = null!;
    private RefreshTokenService _service = null!;
    private User _user = null!;

    public RefreshTokenServiceTests(PostgisFixture fixture) => _fixture = fixture;

    public async Task InitializeAsync()
    {
        _factory = new AuthApiFactory { ConnectionString = _fixture.ConnectionString };
        _scope = _factory.Services.CreateScope();
        _db = _scope.ServiceProvider.GetRequiredService<AppDbContext>();
        _service = new RefreshTokenService(_db);

        _user = new User
        {
            Id = Guid.NewGuid(),
            Alias = $"rts-{Guid.NewGuid():N}"[..20],
            Email = $"rts-{Guid.NewGuid():N}@test.mx",
        };
        _db.Users.Add(_user);
        await _db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        _scope.Dispose();
        await _factory.DisposeAsync();
    }

    [Fact]
    public async Task IssueAsync_with_rememberMe_true_sets_30_day_lifetime()
    {
        var (entity, raw) = await _service.IssueAsync(_user, rememberMe: true);
        raw.Should().NotBeNullOrWhiteSpace();
        entity.UserId.Should().Be(_user.Id);
        entity.ExpiresAt.Should().BeAfter(DateTimeOffset.UtcNow.AddDays(29));
    }

    [Fact]
    public async Task IssueAsync_with_rememberMe_false_sets_session_lifetime()
    {
        var (entity, raw) = await _service.IssueAsync(_user, rememberMe: false);
        raw.Should().NotBeNullOrWhiteSpace();
        entity.UserId.Should().Be(_user.Id);
        entity.ExpiresAt.Should().BeBefore(DateTimeOffset.UtcNow.AddHours(13));
    }

    [Fact]
    public async Task RotateAsync_returns_null_when_token_not_found()
    {
        var result = await _service.RotateAsync("nonexistent-raw-token", _user);
        result.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_returns_null_when_user_mismatch()
    {
        var (_, raw) = await _service.IssueAsync(_user);
        var otherUser = new User
        {
            Id = Guid.NewGuid(),
            Alias = $"other-{Guid.NewGuid():N}"[..20],
            Email = $"other-{Guid.NewGuid():N}@test.mx",
        };
        _db.Users.Add(otherUser);
        await _db.SaveChangesAsync();

        var result = await _service.RotateAsync(raw, otherUser);
        result.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_returns_null_when_token_expired()
    {
        var (entity, raw) = await _service.IssueAsync(_user);
        entity.ExpiresAt = DateTimeOffset.UtcNow.AddMinutes(-5);
        await _db.SaveChangesAsync();

        var result = await _service.RotateAsync(raw, _user);
        result.Should().BeNull();
    }

    [Fact]
    public async Task RotateAsync_with_session_bound_token_propagates_session_expiry()
    {
        var (_, raw) = await _service.IssueAsync(_user, rememberMe: false);
        var rotated = await _service.RotateAsync(raw, _user);
        rotated.Should().NotBeNull();
        rotated!.Value.Entity.ExpiresAt.Should().BeBefore(DateTimeOffset.UtcNow.AddHours(13));
    }

    [Fact]
    public async Task RotateAsync_reused_within_grace_returns_pair()
    {
        var (_, raw) = await _service.IssueAsync(_user);
        var firstRotate = await _service.RotateAsync(raw, _user);
        firstRotate.Should().NotBeNull();

        // Reusing the first raw token within grace (30s) should return a valid pair
        var graceRotate = await _service.RotateAsync(raw, _user);
        graceRotate.Should().NotBeNull();
    }

    [Fact]
    public async Task RotateAsync_reused_outside_grace_revokes_all_tokens()
    {
        var (_, raw) = await _service.IssueAsync(_user);
        var firstRotate = await _service.RotateAsync(raw, _user);
        firstRotate.Should().NotBeNull();

        // Backdate RevokedAt past the 30s grace
        var hash = RefreshTokenService.Hash(raw);
        var token = await _db.RefreshTokens.SingleAsync(t => t.TokenHash == hash);
        token.RevokedAt = DateTimeOffset.UtcNow.AddMinutes(-2);
        await _db.SaveChangesAsync();

        var replayRotate = await _service.RotateAsync(raw, _user);
        replayRotate.Should().BeNull();

        // All user tokens must now be revoked
        var unrevoked = await _db.RefreshTokens.CountAsync(t => t.UserId == _user.Id && t.RevokedAt == null);
        unrevoked.Should().Be(0);
    }

    [Fact]
    public async Task RevokeAsync_revokes_specific_token()
    {
        var (_, raw) = await _service.IssueAsync(_user);
        await _service.RevokeAsync(raw);

        var hash = RefreshTokenService.Hash(raw);
        var token = await _db.RefreshTokens.AsNoTracking().SingleAsync(t => t.TokenHash == hash);
        token.RevokedAt.Should().NotBeNull();
    }

    [Fact]
    public async Task RevokeAllForUserAsync_revokes_all_active_tokens()
    {
        await _service.IssueAsync(_user);
        await _service.IssueAsync(_user);

        await _service.RevokeAllForUserAsync(_user.Id);

        var active = await _db.RefreshTokens.CountAsync(t => t.UserId == _user.Id && t.RevokedAt == null);
        active.Should().Be(0);
    }
}
