using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Engagement.Application.Comments.Likes;

/// <summary>Everything said about one video: every feedback of its likes and every comment under it, with the answers.</summary>
public sealed class GetVideoLikeConversation(IVideoLikeReport report) : IUseCase<VideoLikeConversationQuery, VideoLikeConversation>
{
    public async Task<Result<VideoLikeConversation>> HandleAsync(VideoLikeConversationQuery query, CancellationToken cancellationToken) =>
        Result<VideoLikeConversation>.Success(await report.ConversationAsync(query.Reference, query.CompanyId, cancellationToken));
}
