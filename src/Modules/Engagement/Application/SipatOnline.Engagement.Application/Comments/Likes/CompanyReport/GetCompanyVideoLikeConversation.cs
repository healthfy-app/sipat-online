using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Comments.Likes.Lists;

namespace SipatOnline.Engagement.Application.Comments.Likes.CompanyReport;

/// <summary>The administrator reads what the people of their own company said about one video.</summary>
public sealed class GetCompanyVideoLikeConversation(LikeReach reach, IVideoLikeFigures figures) : IUseCase<CompanyVideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(CompanyVideoLikeConversationQuery query, CancellationToken cancellationToken)
    {
        var scope = await reach.OfAsync(LikesOf.ThisCompany, cancellationToken);
        return scope.IsSuccess
            ? Result<VideoLikeConversation>.Success(VideoLikeConversationView.Of(await figures.SaidAsync(query.Reference, scope.Value, cancellationToken)))
            : scope.Error;
    }
}
