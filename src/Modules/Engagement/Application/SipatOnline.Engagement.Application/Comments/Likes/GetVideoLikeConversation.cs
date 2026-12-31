using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video in the companies of who asks (or one of them): every feedback of its likes and every comment under it, with the answers.</summary>
public sealed class GetVideoLikeConversation(LikeReach reach, IVideoLikeFigures figures) : IUseCase<VideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(VideoLikeConversationQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(LikesOf.Companies(query.CompanyId), cancellationToken);
        return scope.IsSuccess
            ? Result<VideoLikeConversation>.Success(VideoLikeConversationView.Of(await figures.SaidAsync(query.Reference, scope.Value, cancellationToken)))
            : scope.Error;
    }
}
