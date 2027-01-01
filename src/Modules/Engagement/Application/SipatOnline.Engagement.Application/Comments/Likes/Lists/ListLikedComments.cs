using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>The comments and the answers behind their totals, with how many likes each one got.</summary>
public sealed class ListLikedComments(LikeReach reach, LikePeriods periods, IVideoLikeLists lists, LikedVideoTitles titles) : IUseCase<LikedCommentsQuery, Page<LikedComment>>
{
    public async Task<Result<Page<LikedComment>>> HandleAsync(LikedCommentsQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(query.Whose, cancellationToken);
        if (!scope.IsSuccess) return scope.Error;
        var comments = await lists.CommentsAsync(scope.Value, periods.Of(query.Days), query.OnlyLiked, query.List, cancellationToken);
        return Result<Page<LikedComment>>.Success(await titles.PutAsync(comments, scope.Value, comment => comment.Reference, (comment, title) => comment with { Title = title }, cancellationToken));
    }
}
