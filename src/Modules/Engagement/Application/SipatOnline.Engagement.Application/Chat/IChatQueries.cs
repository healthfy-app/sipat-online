using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat;

/// <summary>What the chat reads as it is shown.</summary>
public interface IChatQueries
{
    /// <summary>The groups the viewer is in (the general one first, then the units by name), with what is new in each.</summary>
    Task<IReadOnlyList<ChatGroup>> GroupsAsync(ChatViewer viewer, CancellationToken cancellationToken);

    /// <summary>How many reports wait for the viewer's moderation.</summary>
    Task<int> WaitingReportsAsync(ChatViewer viewer, CancellationToken cancellationToken);

    /// <summary>With <paramref name="after"/>: what came since. Otherwise the last page, or the one before <paramref name="before"/>.</summary>
    Task<ChatPage> PageAsync(ChatViewer viewer, ChatPlace place, long? after, long? before, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChatReport>> ReportsAsync(ChatViewer viewer, CancellationToken cancellationToken);

    Task<IReadOnlyList<ChatMuted>> MutedAsync(ChatViewer viewer, CancellationToken cancellationToken);

    /// <summary>What was done in the company's chat, the newest first. Never what a message said.</summary>
    Task<IReadOnlyList<ChatAuditLine>> AuditAsync(Guid tenant, CancellationToken cancellationToken);
}
