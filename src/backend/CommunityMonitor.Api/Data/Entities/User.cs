using System.ComponentModel.DataAnnotations.Schema;

namespace CommunityMonitor.Api.Data.Entities;

public enum UserRole
{
    User,
    Admin,
}

public sealed class User
{
    [Column("id")]
    public Guid Id { get; set; }

    [Column("alias")]
    public required string Alias { get; set; }

    [Column("email")]
    public string? Email { get; set; }

    [Column("phone")]
    public string? Phone { get; set; }

    [Column("password_hash")]
    public string? PasswordHash { get; set; }

    [Column("oauth_sub")]
    public string? OAuthSub { get; set; }

    [Column("role")]
    public UserRole Role { get; set; } = UserRole.User;

    [Column("level")]
    public int Level { get; set; }

    [Column("suspended_at")]
    public DateTimeOffset? SuspendedAt { get; set; }

    [Column("created_at")]
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    public List<Consent> Consents { get; set; } = [];
}
