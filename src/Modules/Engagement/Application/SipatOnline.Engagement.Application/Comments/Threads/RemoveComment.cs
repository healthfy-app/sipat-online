using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>Their own words are always theirs to take back, even with the training over or the comments switched off.</summary>
public sealed class RemoveComment(CommentAccess access, ICommentDirectory directory, ICommentStore comments, CommentRemoval removal) : IUseCase<RemoveCommentCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        var viewer = found.Value;
        var comment = await comments.FindAsync(command.CommentId, cancellationToken);
        if (comment is null || (comment.AuthorId != viewer.User && !await directory.HasTrainingAsync(viewer, comment.TrainingId, cancellationToken)))
            return CommentErrors.NoComment;
        return await removal.RemoveAsync(viewer, comment, moderated: false, cancellationToken);
    }
}
