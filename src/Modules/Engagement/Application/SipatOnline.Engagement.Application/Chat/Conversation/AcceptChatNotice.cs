using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>The person confirms the notice of the chat, once per version of its text.</summary>
public sealed class AcceptChatNotice(ChatAccess access, IChatPresence presence, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<AcceptChatNoticeCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(AcceptChatNoticeCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        return await changes.KeepAsync(
            async token => ChangeTrace.When(
                await presence.AcceptAsync(viewer, clock.GetUtcNow(), token), lines.OnPerson(ChatAuditActions.NoticeAccepted, viewer.User)),
            cancellationToken);
    }
}
