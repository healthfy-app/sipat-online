using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Observation;

/// <summary>The comments under a video as the company's participants read them, for the operation to look at.</summary>
public sealed class ListObservedComments(ObservedVideos videos, ICommentQueries queries) : IUseCase<ObservedCommentsQuery, VideoCommentPage>
{
    public async Task<Result<VideoCommentPage>> HandleAsync(ObservedCommentsQuery query, CancellationToken cancellationToken)
    {
        var found = await videos.FindAsync(query.TrackId, query.LessonId, cancellationToken);
        if (!found.IsSuccess) return Result<VideoCommentPage>.Failure(found.Error);
        var (observer, place) = found.Value;
        return Result<VideoCommentPage>.Success(observer.Enabled
            ? await queries.PageAsync(observer, place, query.Before, cancellationToken)
            : VideoCommentPage.Off(observer));
    }
}
