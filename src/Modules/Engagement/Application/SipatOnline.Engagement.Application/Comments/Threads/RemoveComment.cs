using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Auditing;
using SipatOnline.Engagement.Application.Comments.Moderation;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>Their own words are always theirs to take back, even with the training over or the comments switched off.</summary>
public sealed class RemoveComment(CommentAccess access, ICommentDirectory directory, ICommentStore comments, CommentChanges changes, CommentRemoval removal)
    : IUseCase<RemoveCommentCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        return found.IsSuccess
            ? await changes.HoldingAsync(command.CommentId, token => RemoveAsync(found.Value, command.CommentId, token), cancellationToken)
            : found.Error;
    }

    private async Task<Result<ChangeTrace>> RemoveAsync(CommentViewer viewer, long commentId, CancellationToken cancellationToken)
    {
        var comment = await comments.FindAsync(commentId, cancellationToken);
        if (comment is null || (comment.AuthorId != viewer.User && !await directory.HasTrainingAsync(viewer, comment.TrainingId, cancellationToken)))
            return CommentErrors.NoComment;
        return await removal.RemoveAsync(viewer, comment, moderated: false, cancellationToken);
    }
}
