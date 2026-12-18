using System.Security.Claims;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;

namespace SipatOnline.Api;

/// <summary>
/// Who went inside a company that is not theirs (the operation, or the manager of its partner) is written down: once per
/// person and company every 8 hours, so a working day is one line and not one per request.
/// </summary>
public static class CompanyEntries
{
    private static readonly TimeSpan Window = TimeSpan.FromHours(8);

    public static async Task WriteAsync(HttpContext context, TenantId company, string via, TenantId? partner)
    {
        var seen = context.RequestServices.GetRequiredService<IMemoryCache>();
        var audit = context.RequestServices.GetRequiredService<IAuditTrail>();
        var clock = context.RequestServices.GetRequiredService<TimeProvider>();
        var actor = context.User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "unknown";
        var key = $"company-entry:{actor}:{company.Value:N}";
        if (seen.TryGetValue(key, out _)) return;
        seen.Set(key, true, Window);
        var subject = partner is { } owner ? $"{via}:{owner.Value:D}" : via;
        await audit.WriteAsync(new AuditRecord(actor, company, "tenant.entered", subject, company.Value.ToString("D"), clock.GetUtcNow()),
            context.RequestAborted);
        // nothing else is pending this early in the request: the line is saved on its own, also for a request that only reads
        await context.RequestServices.GetRequiredService<PlatformDbContext>().SaveChangesAsync(context.RequestAborted);
    }
}
