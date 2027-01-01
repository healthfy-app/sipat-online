using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes.Lists;

/// <summary>Who liked a comment under a video, or an answer to one.</summary>
public sealed class ListCommentLikers(LikeReach reach, LikePeriods periods, IVideoLikeLists lists) : IUseCase<CommentLikersQuery, Page<CommentLiker>>
{
    public async Task<Result<Page<CommentLiker>>> HandleAsync(CommentLikersQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(query.Whose, cancellationToken);
        return scope.IsSuccess
            ? Result<Page<CommentLiker>>.Success(await lists.OfCommentAsync(scope.Value, query.CommentId, periods.Of(query.Days), query.List, cancellationToken))
            : scope.Error;
    }
}
