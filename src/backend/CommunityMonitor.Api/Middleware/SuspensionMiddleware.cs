using System.Security.Claims;
using CommunityMonitor.Api.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace CommunityMonitor.Api.Middleware;

public sealed class SuspensionMiddleware(RequestDelegate next)
{
    private static readonly TimeSpan CacheTtl = TimeSpan.FromSeconds(30);

    public async Task InvokeAsync(
        HttpContext context, AppDbContext db, IMemoryCache cache)
    {
        var sub = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? context.User.FindFirstValue("sub");
        if (context.User.Identity?.IsAuthenticated == true && Guid.TryParse(sub, out var userId))
        {
            var suspended = await cache.GetOrCreateAsync($"susp:{userId}", async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = CacheTtl;
                return await db.Users
                    .Where(u => u.Id == userId)
                    .Select(u => u.SuspendedAt != null)
                    .FirstOrDefaultAsync(context.RequestAborted);
            });
            if (suspended)
            {
                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                return;
            }
        }

        await next(context);
    }
}
