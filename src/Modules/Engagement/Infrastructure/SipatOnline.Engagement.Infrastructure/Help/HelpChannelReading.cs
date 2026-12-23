using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help;
using SipatOnline.Engagement.Domain.Help;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>The help as the chat of the company shows it to one of its people, or to the operation inside it.</summary>
public sealed class HelpChannelReading(PlatformDbContext db, HelpReach reach)
{
    public async Task<ChatHelp> ReadAsync(HelpViewer viewer, CancellationToken cancellationToken)
    {
        if (!viewer.Reach.WholeCompany && !viewer.Enabled) return new ChatHelp(false, false, 0, 0, 0);
        var all = db.HelpRequests.AsNoTracking();
        if (!viewer.Reach.WholeCompany)
        {
            var waiting = viewer.Reach.Manages ? await reach.Of(HelpScope.ToAnswer(viewer)).CountAsync(item => item.Status == HelpStatus.Waiting, cancellationToken) : 0;
            var mine = await all.Where(item => item.RequesterId == viewer.User && !item.ToOperation && (item.Status != HelpStatus.Closed || item.LastAnswerId > item.RequesterReadId))
                .Select(item => new { Open = item.Status != HelpStatus.Closed, Unread = item.LastAnswerId > item.RequesterReadId }).ToListAsync(cancellationToken);
            return new ChatHelp(true, viewer.Reach.Manages, waiting, mine.Count(item => item.Unread), mine.Count(item => item.Open));
        }

        if (viewer.Partner)
            return new ChatHelp(false, true, await all.CountAsync(item => !item.ToOperation && item.Status == HelpStatus.Waiting, cancellationToken), 0, 0, Support: false);

        var found = await all.Where(item => item.ToOperation ? item.Status != HelpStatus.Closed || item.LastAnswerId > item.RequesterReadId : item.Status == HelpStatus.Waiting)
            .GroupBy(item => new { item.ToOperation, Open = item.Status != HelpStatus.Closed, Unread = item.LastAnswerId > item.RequesterReadId })
            .Select(group => new { group.Key.ToOperation, group.Key.Open, group.Key.Unread, Count = group.Count() }).ToListAsync(cancellationToken);
        return new ChatHelp(false, true, found.Where(item => !item.ToOperation).Sum(item => item.Count),
            // what the operation answered is news for the company, not for the operation looking at it
            viewer.Operation ? 0 : found.Where(item => item.ToOperation && item.Unread).Sum(item => item.Count),
            found.Where(item => item.ToOperation && item.Open).Sum(item => item.Count), Support: true);
    }
}
