using SipatOnline.Engagement.Domain.Comments;

namespace SipatOnline.Engagement.Application.Comments.Observation;

/// <summary>The videos of the company's days, found by the day itself: whoever it was given to.</summary>
public interface IOpenVideos
{
    /// <summary>Null when the day does not have it, or has not opened.</summary>
    Task<CommentPlace?> FindAsync(Guid trackId, Guid lessonId, CancellationToken cancellationToken);
}
