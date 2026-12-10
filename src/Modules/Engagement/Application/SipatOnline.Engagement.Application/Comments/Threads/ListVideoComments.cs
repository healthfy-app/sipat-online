using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Threads;

/// <summary>The comments under a video, a page at a time. Where they are off, the page says so and has none.</summary>
public sealed class ListVideoComments(CommentAccess access, ICommentDirectory directory, ICommentQueries queries) : IUseCase<VideoCommentsQuery, VideoCommentPage>
{
    public async Task<Result<VideoCommentPage>> HandleAsync(VideoCommentsQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<VideoCommentPage>.Failure(found.Error);
        var viewer = found.Value;
        if (!viewer.Enabled) return Result<VideoCommentPage>.Success(new VideoCommentPage(false, false, false, viewer.Name, viewer.Picture, 0, [], false));
        return await directory.PlaceAsync(viewer, query.TrackId, query.LessonId, cancellationToken) is { } place
            ? Result<VideoCommentPage>.Success(await queries.PageAsync(viewer, place, query.Before, cancellationToken))
            : Result<VideoCommentPage>.Failure(CommentErrors.NoVideo);
    }
}
