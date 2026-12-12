using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

public sealed class RemoveModeratedComment(CommentAccess access, CommentRemoval removal) : IUseCase<RemoveModeratedCommentCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveModeratedCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratedAsync(command.CommentId, cancellationToken);
        return found.IsSuccess ? await removal.RemoveAsync(found.Value.Viewer, found.Value.Comment, moderated: true, cancellationToken) : Result<bool>.Failure(found.Error);
    }
}
