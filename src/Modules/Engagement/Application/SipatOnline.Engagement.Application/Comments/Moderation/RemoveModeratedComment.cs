using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>The moderation takes a comment out of sight from its own page, where it reads what every video got.</summary>
public sealed class RemoveModeratedComment(CommentAccess access, CommentChanges changes, CommentRemoval removal) : IUseCase<RemoveModeratedCommentCommand, Done>
{
    public Task<Result<Done>> HandleAsync(RemoveModeratedCommentCommand command, CancellationToken cancellationToken) =>
        changes.HoldingAsync(command.CommentId, async token =>
        {
            var found = await access.ModeratedAsync(command.CommentId, token);
            return found.IsSuccess ? await removal.RemoveAsync(found.Value.Viewer, found.Value.Comment, moderated: true, token) : found.Error;
        }, cancellationToken);
}
