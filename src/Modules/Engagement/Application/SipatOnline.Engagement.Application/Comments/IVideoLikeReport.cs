namespace SipatOnline.Engagement.Application.Comments;

/// <summary>What the operation reads of the likes of every company: which videos are liked, where, and what was said.</summary>
public interface IVideoLikeReport
{
    Task<VideoLikeReport> ReportAsync(Guid? companyId, int? days, CancellationToken cancellationToken);

    Task<VideoLikeConversation> ConversationAsync(string reference, Guid? companyId, CancellationToken cancellationToken);
}
