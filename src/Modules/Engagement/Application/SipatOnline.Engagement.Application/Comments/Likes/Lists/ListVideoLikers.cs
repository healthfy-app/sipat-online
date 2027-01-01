using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>The people who liked something in the period, with how much each one liked.</summary>
public sealed class ListVideoLikers(LikeReach reach, LikePeriods periods, IVideoLikeLists lists) : IUseCase<VideoLikersQuery, Page<Liker>>
{
    public async Task<Result<Page<Liker>>> HandleAsync(VideoLikersQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(query.Whose, cancellationToken);
        return scope.IsSuccess
            ? Result<Page<Liker>>.Success(await lists.PeopleAsync(scope.Value, periods.Of(query.Days), query.List, cancellationToken))
            : scope.Error;
    }
}
