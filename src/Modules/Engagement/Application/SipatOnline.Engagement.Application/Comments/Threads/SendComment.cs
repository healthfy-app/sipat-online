using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>Writes a comment under the video, or an answer: the answer to an answer joins the same conversation.</summary>
public sealed class SendComment(
    CommentAccess access, ICommentDirectory directory, ICommentStore comments, CommentWindow window, CommentWriting writing, CommentPosting posting)
    : IUseCase<SendCommentCommand, VideoComment>
{
    public async Task<Result<VideoComment>> HandleAsync(SendCommentCommand command, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<VideoComment>.Failure(found.Error);
        var viewer = found.Value;
        if (await directory.PlaceAsync(viewer, command.TrackId, command.LessonId, cancellationToken) is not { } place) return Result<VideoComment>.Failure(CommentErrors.NoVideo);
        if (await window.RefuseAsync(place.Training, cancellationToken) is { } ended) return Result<VideoComment>.Failure(ended);
        long? root = null;
        if (command.ParentId is { } asked)
        {
            var parent = await comments.FindAsync(asked, cancellationToken);
            root = parent is { InSight: true } && parent.IsUnder(place.Training, place.Video) ? parent.ConversationId : null;
            if (root is null || !await comments.InSightAsync(root.Value, cancellationToken)) return Result<VideoComment>.Failure(CommentErrors.NoParent);
        }

        var body = await writing.CheckAsync(viewer, command.Text, cancellationToken);
        if (!body.IsSuccess) return Result<VideoComment>.Failure(body.Error);
        var row = await posting.PostAsync(viewer, place, root, body.Value, answers: false, cancellationToken);
        return Result<VideoComment>.Success(new VideoComment(row.Id, viewer.Name, viewer.Picture, true, row.FromOperation, row.FromCompany, row.Body, row.SentAt, 0, []));
    }
}
