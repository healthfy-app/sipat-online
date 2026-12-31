using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes.CompanyReport;

/// <summary>The administrator reads what the people of their own company said about one video.</summary>
public sealed class GetCompanyVideoLikeConversation(CommentAccess access, IVideoLikeFigures figures) : IUseCase<CompanyVideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(CompanyVideoLikeConversationQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return found.Error;
        if (!found.Value.Reach.WholeCompany) return CommentErrors.AdministratorReadsLikes;
        return Result<VideoLikeConversation>.Success(VideoLikeConversationView.Of(await figures.SaidAsync(query.Reference, CompanyScope.Of(found.Value.Tenant), cancellationToken)));
    }
}
