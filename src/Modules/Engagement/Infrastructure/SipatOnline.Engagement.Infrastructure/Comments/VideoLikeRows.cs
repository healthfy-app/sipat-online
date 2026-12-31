using Microsoft.EntityFrameworkCore;
using SipatOnline.Engagement.Domain.Comments;
using SipatOnline.Infrastructure.Persistence.Engagement.Comments;

namespace SipatOnline.Engagement.Infrastructure.Comments;

/// <summary>The rows of the likes, by where they are.</summary>
internal static class VideoLikeRows
{
    /// <summary>The likes of a video inside a training.</summary>
    public static IQueryable<VideoLikeEntity> Under(this IQueryable<VideoLikeEntity> likes, CommentPlace place) =>
        likes.AsNoTracking().Where(item => item.SipatEventId == place.Training && item.VideoReference == place.Video);
}
