using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video in the companies of who asks (or one of them): every feedback of its likes and every comment under it, with the answers.</summary>
public sealed class GetVideoLikeConversation(ICompanyAudience audience, IVideoLikeReport report) : IUseCase<VideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(VideoLikeConversationQuery query, CancellationToken cancellationToken) =>
        await audience.ScopeAsync(cancellationToken) is { } scope
            ? Result<VideoLikeConversation>.Success(await report.ConversationAsync(query.Reference, scope.Narrow(query.CompanyId), cancellationToken))
            : Result<VideoLikeConversation>.Failure(CommentErrors.NoCompanies);
}
