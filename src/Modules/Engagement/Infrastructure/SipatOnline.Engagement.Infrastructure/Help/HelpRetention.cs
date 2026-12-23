using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The requests for help past their time. In the same round, an answered one nobody wrote in for long is closed.</summary>
public sealed class HelpRetention(PlatformDbContext db, HelpOptions options) : IRetention
{
    public string Subject => "help requests";

    public async Task<int> PurgeAsync(DateTimeOffset now, CancellationToken cancellationToken)
    {
        var quiet = now - options.Quiet;
        await db.HelpRequests.Where(item => item.Status == HelpStatus.Answered && item.LastMessageAt < quiet)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, HelpStatus.Closed).SetProperty(item => item.ClosedAt, now), cancellationToken);
        var limit = now - options.Kept;
        return await db.HelpRequests.Where(item => item.LastMessageAt < limit).ExecuteDeleteAsync(cancellationToken);
    }
}
