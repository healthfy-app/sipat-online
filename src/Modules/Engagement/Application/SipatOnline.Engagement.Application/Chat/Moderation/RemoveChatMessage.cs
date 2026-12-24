using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>
/// The author takes their own message back; who moderates removes anyone's, with a reason. A unit whose group was closed
/// keeps both: what was said there is still theirs to take back, and to decide about.
/// </summary>
public sealed class RemoveChatMessage(
    ChatAccess access, IChatPosts posts, IChatComplaints complaints, AuditedChange changes, AuditLines lines, TimeProvider clock)
    : IUseCase<RemoveChatMessageCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        return found.IsSuccess ? await changes.KeepAsync(token => RemoveAsync(found.Value, command, token), cancellationToken) : found.Error;
    }

    private async Task<Result<ChangeTrace>> RemoveAsync(ChatViewer viewer, RemoveChatMessageCommand command, CancellationToken cancellationToken)
    {
        var post = await posts.HoldAsync(command.MessageId, cancellationToken);
        if (post is null) return ChatErrors.NoMessage;
        var own = post.AuthorId == viewer.User;
        if (!own && !(viewer.Moderates && await posts.ModeratedAsync(viewer, post.Id, cancellationToken)))
            return await access.SeesAsync(viewer, post.UnitId, cancellationToken) ? ChatErrors.AuthorOrModeration : ChatErrors.NoMessage;

        var now = clock.GetUtcNow();
        // someone who takes back their own message does not end what was reported about it; who moderates ends it, even when
        // the author had already taken the message away
        if (!own) await complaints.SettleAllAsync(post.Id, viewer.User, now, cancellationToken);
        if (!post.Remove(viewer.User, ChatWords.Short(command.Reason, ChatLimits.RemovalReasonLength), now)) return ChangeTrace.None;
        await posts.UpdateAsync(post, cancellationToken);
        return ChangeTrace.Of(lines.OnMessage(own ? ChatAuditActions.MessageRemovedByAuthor : ChatAuditActions.MessageRemoved, post.Id));
    }
}
