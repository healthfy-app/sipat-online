using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Conversation;

/// <summary>The person confirms the notice of the chat, once per version of its text.</summary>
public sealed class AcceptChatNotice(ChatAccess access, IChatPresence presence, IChatPosts posts, ChatAudit audit, TimeProvider clock)
    : IUseCase<AcceptChatNoticeCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(AcceptChatNoticeCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        if (await presence.AcceptAsync(viewer, clock.GetUtcNow(), cancellationToken))
        {
            await audit.PersonAsync(viewer, "chat.notice.accepted", viewer.User, cancellationToken);
            await posts.SaveAsync(cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
