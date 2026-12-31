using CommunityMonitor.Api.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace CommunityMonitor.Api.Data;

public static class AdminSeeder
{

    public static async Task SeedAsync(AppDbContext db, IConfiguration config, ILogger logger)
    {
        var email = config["ADMIN_SEED_EMAIL"]?.Trim().ToLowerInvariant();
        var password = config["ADMIN_SEED_PASSWORD"];

        if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
            return;
        if (string.IsNullOrEmpty(email) || string.IsNullOrEmpty(password))
            throw new InvalidOperationException(
                "ADMIN_SEED_EMAIL and ADMIN_SEED_PASSWORD must be set together");
        if (password.Length < 8)
            throw new InvalidOperationException(
                "ADMIN_SEED_PASSWORD must be at least 8 characters");

        if (await db.Users.AnyAsync(u => u.Email == email))
            return;

        var aliasBase = email.Split('@')[0];
        var alias = aliasBase;
        var i = 1;
        while (await db.Users.AnyAsync(u => u.Alias == alias))
            alias = $"{aliasBase}{++i}";

        db.Users.Add(new User
        {
            Id = Guid.NewGuid(),
            Alias = alias,
            Email = email,
            PasswordHash = BCrypt.Net.BCrypt.HashPassword(password),
            Role = UserRole.Admin,
        });
        await db.SaveChangesAsync();

        if (logger.IsEnabled(LogLevel.Information))
        {
            logger.LogInformation("Seeded admin user {Email}", email);
        }
    }
}
