using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>The likes behind the total, a bar of the chart, a video or the feedbacks, one by one.</summary>
public sealed class ListVideoLikes(LikeReach reach, LikePeriods periods, IVideoLikeLists lists, LikedVideoTitles titles) : IUseCase<VideoLikesQuery, Page<GivenLike>>
{
    public async Task<Result<Page<GivenLike>>> HandleAsync(VideoLikesQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(query.Whose, cancellationToken);
        if (!scope.IsSuccess) return scope.Error;
        var likes = await lists.LikesAsync(scope.Value, new LikesAsked(periods.Of(query.Days), query.Day, query.Video, query.OnlyWithWords), query.List, cancellationToken);
        return Result<Page<GivenLike>>.Success(await titles.PutAsync(likes, scope.Value, like => like.Reference, (like, title) => like with { Title = title }, cancellationToken));
    }
}
