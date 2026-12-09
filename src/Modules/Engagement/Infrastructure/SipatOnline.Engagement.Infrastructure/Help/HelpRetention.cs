using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Engagement.Infrastructure.Comments;
using SipatOnline.Engagement.Infrastructure.Chat;
using SipatOnline.Infrastructure.Help;
using SipatOnline.Infrastructure.Comments;
using SipatOnline.Infrastructure;
using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>How long a request is kept, and how long one that was answered waits for who asked.</summary>
public static class HelpRetention
{
    /// <summary>After the last message; a year, so what was asked in one SIPAT is still there in the next.</summary>
    public static readonly TimeSpan Kept = TimeSpan.FromDays(365);

    /// <summary>An answered request nobody wrote in for this long is over.</summary>
    public static readonly TimeSpan Quiet = TimeSpan.FromDays(10);

    public static async Task<int> PurgeAsync(PlatformDbContext db, DateTimeOffset now, CancellationToken token)
    {
        var quiet = now - Quiet;
        await db.HelpRequests.Where(item => item.Status == HelpStatus.Answered && item.LastMessageAt < quiet)
            .ExecuteUpdateAsync(set => set.SetProperty(item => item.Status, HelpStatus.Closed).SetProperty(item => item.ClosedAt, now), token);
        var limit = now - Kept;
        return await db.HelpRequests.Where(item => item.LastMessageAt < limit).ExecuteDeleteAsync(token);
    }
}
