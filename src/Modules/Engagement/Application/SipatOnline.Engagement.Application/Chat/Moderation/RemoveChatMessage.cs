using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Chat;

namespace SipatOnline.Engagement.Application.Chat.Moderation;

/// <summary>The author takes their own message back; who moderates removes anyone's, with a reason.</summary>
public sealed class RemoveChatMessage(ChatAccess access, IChatPosts posts, IChatComplaints complaints, ChatAudit audit, TimeProvider clock)
    : IUseCase<RemoveChatMessageCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveChatMessageCommand command, CancellationToken cancellationToken)
    {
        var found = await access.OpenViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<bool>.Failure(found.Error);
        var viewer = found.Value;
        var post = await posts.FindAsync(command.MessageId, cancellationToken);
        if (post is null || !await access.SeesAsync(viewer, post.UnitId, cancellationToken)) return Result<bool>.Failure(ChatErrors.NoMessage);
        var own = post.AuthorId == viewer.User;
        if (!own && !await posts.ModeratedAsync(viewer, post.Id, cancellationToken)) return Result<bool>.Failure(ChatErrors.AuthorOrModeration);

        var now = clock.GetUtcNow();
        if (!post.Remove(viewer.User, ChatWords.Short(command.Reason, ChatLimits.RemovalReasonLength), now)) return Result<bool>.Success(true);
        posts.Put(post);
        // someone who takes back their own message does not end what was reported about it
        if (!own) await complaints.ResolveAsync(post.Id, viewer.User, now, cancellationToken);
        await audit.MessageAsync(viewer, own ? "chat.message.removed_by_author" : "chat.message.removed", post.Id, cancellationToken);
        await posts.SaveAsync(cancellationToken);
        return Result<bool>.Success(true);
    }
}
