using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What the operation reads of the likes of every company: which videos are liked, where, and what was said.</summary>
public interface IVideoLikeReport
{
    Task<VideoLikeReport> ReportAsync(CompanyScope scope, int? days, CancellationToken cancellationToken);

    Task<VideoLikeConversation> ConversationAsync(string reference, CompanyScope scope, CancellationToken cancellationToken);
}
