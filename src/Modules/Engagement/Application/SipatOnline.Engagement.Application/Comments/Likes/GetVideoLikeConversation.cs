using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video in the companies of who asks (or one of them): every feedback of its likes and every comment under it, with the answers.</summary>
public sealed class GetVideoLikeConversation(ICompanyAudience audience, IVideoLikeFigures figures) : IUseCase<VideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(VideoLikeConversationQuery query, CancellationToken cancellationToken) =>
        await audience.ScopeAsync(cancellationToken) is { } scope
            ? Result<VideoLikeConversation>.Success(VideoLikeConversationView.Of(await figures.SaidAsync(query.Reference, scope.Narrow(query.CompanyId), cancellationToken)))
            : CommentErrors.NoCompanies;
}
