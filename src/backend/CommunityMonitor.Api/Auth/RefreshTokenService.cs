using System.Security.Cryptography;
using CommunityMonitor.Api.Data;
using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CommunityMonitor.Api.Auth;

public sealed class RefreshTokenService(AppDbContext db)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    private static readonly TimeSpan SessionLifetime = TimeSpan.FromHours(12);

    private static readonly TimeSpan ReuseGrace = TimeSpan.FromSeconds(30);

    public static string Hash(string token) =>
        Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(token)));

    private static string NewRaw() => Convert.ToBase64String(RandomNumberGenerator.GetBytes(48));

    private static bool IsSessionBound(RefreshToken token) =>
        token.ExpiresAt - token.CreatedAt <= SessionLifetime;

    private static RefreshToken NewToken(User user, string raw, DateTimeOffset? expiresAt = null) => new()
    {
        Id = Guid.NewGuid(),
        UserId = user.Id,
        TokenHash = Hash(raw),
        ExpiresAt = expiresAt ?? DateTimeOffset.UtcNow + Lifetime,
    };

    private async Task<(RefreshToken Entity, string Raw)> IssuePairAsync(
        User user, DateTimeOffset? expiresAt = null)
    {
        var raw = NewRaw();
        var token = NewToken(user, raw, expiresAt);
        db.RefreshTokens.Add(token);
        await db.SaveChangesAsync();
        return (token, raw);
    }

    public async Task<(RefreshToken Entity, string Raw)> IssueAsync(User user, bool rememberMe = true)
    {

        var cutoff = DateTimeOffset.UtcNow - TimeSpan.FromDays(7);
        await db.RefreshTokens
            .Where(t => t.RevokedAt < cutoff || t.ExpiresAt < cutoff)
            .ExecuteDeleteAsync();
        return await IssuePairAsync(
            user, rememberMe ? null : DateTimeOffset.UtcNow + SessionLifetime);
    }

    public async Task<(RefreshToken Entity, string Raw)?> RotateAsync(string presentedToken, User user)
    {
        var hash = Hash(presentedToken);
        var existing = await db.RefreshTokens.FirstOrDefaultAsync(t => t.TokenHash == hash);
        var now = DateTimeOffset.UtcNow;
        if (existing is null || existing.UserId != user.Id || existing.ExpiresAt <= now)
            return null;

        var sessionExpiry = IsSessionBound(existing) ? existing.ExpiresAt : (DateTimeOffset?)null;

        if (existing.RevokedAt is not null)
        {
            if (existing.ReplacedById is not null && existing.RevokedAt > now - ReuseGrace)
                return await IssuePairAsync(user, sessionExpiry);
            await RevokeAllForUserAsync(user.Id);
            return null;
        }

        var raw = NewRaw();
        var replacement = NewToken(user, raw, sessionExpiry);
        db.RefreshTokens.Add(replacement);

        var claimed = await db.RefreshTokens
            .Where(t => t.Id == existing.Id && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s
                .SetProperty(t => t.RevokedAt, now)
                .SetProperty(t => t.ReplacedById, replacement.Id));
        if (claimed == 0)
        {
            db.RefreshTokens.Remove(replacement);
            var current = await db.RefreshTokens
                .AsNoTracking()
                .FirstOrDefaultAsync(t => t.Id == existing.Id);
            if (current is { ReplacedById: not null } && current.RevokedAt > now - ReuseGrace)
                return await IssuePairAsync(user, sessionExpiry);
            await RevokeAllForUserAsync(user.Id);
            return null;
        }

        existing.ReplacedById = replacement.Id;
        await db.SaveChangesAsync();
        return (replacement, raw);
    }

    public async Task RevokeAllForUserAsync(Guid userId)
    {
        await db.RefreshTokens
            .Where(t => t.UserId == userId && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow));
    }

    public async Task RevokeAsync(string presentedToken)
    {
        var hash = Hash(presentedToken);
        await db.RefreshTokens
            .Where(t => t.TokenHash == hash && t.RevokedAt == null)
            .ExecuteUpdateAsync(s => s.SetProperty(t => t.RevokedAt, DateTimeOffset.UtcNow));
    }
}
