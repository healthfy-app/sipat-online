using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Who is at a video, and the video, when the day is theirs and has opened.</summary>
public sealed class VideoLikePlace(CommentAccess access, ICommentDirectory directory, CommentWindow window)
{
    public async Task<Result<(CommentViewer Viewer, CommentPlace Place)>> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<(CommentViewer, CommentPlace)>.Failure(found.Error);
        return await directory.PlaceAsync(found.Value, trackId, lessonId, cancellationToken) is { } place
            ? Result<(CommentViewer, CommentPlace)>.Success((found.Value, place))
            : Result<(CommentViewer, CommentPlace)>.Failure(CommentErrors.NoVideo);
    }

    /// <summary>The same, to change the like or its words: the training has not ended.</summary>
    public async Task<Result<(CommentViewer Viewer, CommentPlace Place)>> FindOpenAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken)
    {
        var found = await FindAsync(trackId, lessonId, cancellationToken);
        if (!found.IsSuccess) return found;
        return await window.RefuseAsync(found.Value.Place.Training, cancellationToken) is { } ended ? Result<(CommentViewer, CommentPlace)>.Failure(ended) : found;
    }
}
