using SipatOnline.Engagement.Application.Chat;

namespace SipatOnline.Engagement.Infrastructure.Chat;

public sealed class EfChatQueries(ChatPageReading page, ChatModerationReading moderation) : IChatQueries
{
    public Task<IReadOnlyList<ChatGroup>> GroupsAsync(ChatViewer viewer, IReadOnlyList<(Guid? Unit, string Name)> groups, CancellationToken cancellationToken) =>
        page.GroupsAsync(viewer, groups, cancellationToken);

    public Task<int> WaitingReportsAsync(ChatViewer viewer, CancellationToken cancellationToken) => moderation.WaitingReportsAsync(viewer, cancellationToken);

    public Task<ChatPage> PageAsync(ChatViewer viewer, ChatPlace place, long? after, long? before, CancellationToken cancellationToken) =>
        page.PageAsync(viewer, place, after, before, cancellationToken);

    public Task<IReadOnlyList<ChatReport>> ReportsAsync(ChatViewer viewer, CancellationToken cancellationToken) => moderation.ReportsAsync(viewer, cancellationToken);

    public Task<IReadOnlyList<ChatMuted>> MutedAsync(ChatViewer viewer, CancellationToken cancellationToken) => moderation.MutedAsync(viewer, cancellationToken);

    public Task<IReadOnlyList<ChatAuditLine>> AuditAsync(Guid tenant, CancellationToken cancellationToken) => moderation.AuditAsync(tenant, cancellationToken);
}
