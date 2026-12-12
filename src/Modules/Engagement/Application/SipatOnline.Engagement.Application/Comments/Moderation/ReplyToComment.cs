using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Moderation;

/// <summary>Answers a comment where the participants read it, as the company (or as the operation's team).</summary>
public sealed class ReplyToComment(CommentAccess access, ICommentStore comments, CommentWriting writing, CommentPosting posting) : IUseCase<ReplyCommentCommand, ModeratedComment>
{
    public async Task<Result<ModeratedComment>> HandleAsync(ReplyCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ModeratorAsync(cancellationToken);
        if (!found.IsSuccess) return Result<ModeratedComment>.Failure(found.Error);
        var viewer = found.Value;
        var parent = await comments.FindModeratedAsync(viewer, command.CommentId, ownToo: false, cancellationToken);
        if (parent is not { InSight: true }) return Result<ModeratedComment>.Failure(CommentErrors.NoComment);
        var body = await writing.CheckAsync(viewer, command.Text, cancellationToken);
        if (!body.IsSuccess) return Result<ModeratedComment>.Failure(body.Error);
        var row = await posting.PostAsync(viewer, new CommentPlace(parent.TrainingId, parent.Video, parent.VideoTitle), parent.ConversationId, body.Value,
            answers: true, cancellationToken);
        return Result<ModeratedComment>.Success(new ModeratedComment(row.Id, row.AuthorId, viewer.Name, viewer.Picture, null, true,
            row.FromOperation, row.FromCompany, false, row.Body, row.SentAt, row.VideoTitle, string.Empty, false, null, false, false, [], null, [], MayModerate: true));
    }
}
