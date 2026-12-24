using SipatOnline.Engagement.Application.Help.Counters;
using SipatOnline.Engagement.Domain.Help;

namespace SipatOnline.Engagement.Application.Help;

/// <summary>
/// The help as the chat of a company shows it to who is there: one of its people, the operation inside it, or the manager
/// of its partner. Every page open asks for it every minute, so all of it is counted in one reading.
/// </summary>
public sealed class HelpChannel(IHelpQueries queries)
{
    private static readonly ChatHelp Off = new(false, false, 0, 0, 0);

    public async Task<ChatHelp> OfAsync(HelpViewer viewer, CancellationToken cancellationToken) =>
        IsOn(viewer) ? Shown(viewer, await queries.NewsAsync(viewer.Answers ? HelpScope.ToAnswer(viewer) : null, AskedBy(viewer), cancellationToken)) : Off;

    /// <summary>The people of a company ask while its help is on. Who administers it still answers, and asks the operation, when it is off.</summary>
    private static bool IsOn(HelpViewer viewer) => viewer.Administers || viewer.Enabled;

    /// <summary>What a person asked; for who administers, the support of the company, which is not the partner's to see.</summary>
    private static HelpScope? AskedBy(HelpViewer viewer) =>
        !viewer.Administers ? HelpScope.Mine(viewer) : viewer.Partner ? null : HelpScope.Support(viewer);

    /// <summary>What the operation answered is news for the company, not for the operation looking at it.</summary>
    public static ChatHelp Shown(HelpViewer viewer, HelpNews news) =>
        new(!viewer.Administers, viewer.Answers, news.Waiting, viewer.Operation ? 0 : news.Unread, news.Open, viewer.Administers && !viewer.Partner);
}
