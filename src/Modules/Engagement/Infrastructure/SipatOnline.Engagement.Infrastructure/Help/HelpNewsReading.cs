using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Infrastructure.Help;

/// <summary>What moves in the help for someone, counted in one reading: every page open asks for it every minute.</summary>
public sealed class HelpNewsReading(HelpReach reach)
{
    public async Task<HelpNews> ReadAsync(HelpScope? answering, HelpScope? asking, CancellationToken cancellationToken)
    {
        var waiting = answering is null ? null : Waiting(answering);
        var asked = asking is null ? null : Asked(asking);
        var moving = waiting is null ? asked : asked is null ? waiting : waiting.Concat(asked);
        if (moving is null) return HelpNews.None;
        return await moving.GroupBy(_ => 1)
            .Select(group => new HelpNews(group.Count(item => item.Waiting), group.Count(item => item.Unread), group.Count(item => item.Open)))
            .SingleOrDefaultAsync(cancellationToken) ?? HelpNews.None;
    }

    private IQueryable<Moving> Waiting(HelpScope scope) => reach.Of(scope).AsNoTracking().Where(item => item.Status == HelpStatus.Waiting)
        .Select(item => new Moving { Waiting = true, Unread = false, Open = false });

    /// <summary>What is not over, and what is over with an answer not read.</summary>
    private IQueryable<Moving> Asked(HelpScope scope) => reach.Of(scope).AsNoTracking().Where(item => item.Status != HelpStatus.Closed || item.LastAnswerId > item.RequesterReadId)
        .Select(item => new Moving { Waiting = false, Unread = item.LastAnswerId > item.RequesterReadId, Open = item.Status != HelpStatus.Closed });

    private sealed class Moving
    {
        public bool Waiting { get; init; }
        public bool Unread { get; init; }
        public bool Open { get; init; }
    }
}
