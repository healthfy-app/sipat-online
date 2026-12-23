using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>The author takes their own message back; who moderates removes anyone's, with a reason.</summary>
public sealed class RemoveChatMessage(ChatAccess access, IChatPosts posts, IChatComplaints complaints, ChatAudit audit, TimeProvider clock)
    : IUseCase<RemoveChatMessageCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        var post = await posts.FindAsync(command.MessageId, cancellationToken);
        if (post is null || !await access.SeesAsync(viewer, post.UnitId, cancellationToken)) return ChatErrors.NoMessage;
        var own = post.AuthorId == viewer.User;
        if (!own && !await posts.ModeratedAsync(viewer, post.Id, cancellationToken)) return ChatErrors.AuthorOrModeration;

        var now = clock.GetUtcNow();
        if (!post.Remove(viewer.User, ChatWords.Short(command.Reason, ChatLimits.RemovalReasonLength), now)) return Done.Success;
        posts.Put(post);
        // someone who takes back their own message does not end what was reported about it
        if (!own) await complaints.ResolveAsync(post.Id, viewer.User, now, cancellationToken);
        await audit.MessageAsync(viewer, own ? "chat.message.removed_by_author" : "chat.message.removed", post.Id, cancellationToken);
        await posts.SaveAsync(cancellationToken);
        return Done.Success;
    }
}
