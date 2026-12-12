using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>The administrator reads what the people of their own company said about one video.</summary>
public sealed class GetCompanyVideoLikeConversation(CommentAccess access, IVideoLikeReport report) : IUseCase<CompanyVideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(CompanyVideoLikeConversationQuery query, CancellationToken cancellationToken)
    {
        var found = await access.ViewerAsync(cancellationToken);
        if (!found.IsSuccess) return Result<VideoLikeConversation>.Failure(found.Error);
        if (!found.Value.Reach.WholeCompany) return Result<VideoLikeConversation>.Failure(CommentErrors.AdministratorReadsLikes);
        return Result<VideoLikeConversation>.Success(CompanyVideoLikes.Of(await report.ConversationAsync(query.Reference, found.Value.Tenant, cancellationToken)));
    }
}
