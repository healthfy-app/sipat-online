using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Videos.Pictures;

namespace SipatOnline.Learning.Infrastructure.Videos;

/// <summary>The bytes in a table of their own, so listing the videos never reads them; the type and the date, with the video.</summary>
public sealed class EfVideoPictureStore(PlatformDbContext db) : IVideoPictureStore
{
    public async Task<VideoPicture?> FindAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var found = await (from video in db.PlatformCourseVideos.AsNoTracking()
                           join thumbnail in db.PlatformVideoThumbnails.AsNoTracking() on video.Id equals thumbnail.VideoId
                           where video.Id == videoId && video.ThumbnailContentType != null
                           select new { thumbnail.Data, video.ThumbnailContentType }).SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new VideoPicture(found.Data, found.ThumbnailContentType!);
    }

    public async Task SetAsync(Guid videoId, VideoPicture picture, DateTimeOffset at, CancellationToken cancellationToken)
    {
        var video = await db.PlatformCourseVideos.SingleAsync(item => item.Id == videoId, cancellationToken);
        var stored = await db.PlatformVideoThumbnails.SingleOrDefaultAsync(item => item.VideoId == videoId, cancellationToken);
        if (stored is null) db.PlatformVideoThumbnails.Add(new PlatformVideoThumbnailEntity { VideoId = videoId, Data = picture.Data });
        else stored.Data = picture.Data;
        video.ThumbnailContentType = picture.ContentType;
        video.ThumbnailUpdatedAt = at;
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task RemoveAsync(Guid videoId, CancellationToken cancellationToken)
    {
        // the video first: stopped halfway, what is left is bytes nobody asks for, never a card that points to nothing
        await db.PlatformCourseVideos.Where(video => video.Id == videoId)
            .ExecuteUpdateAsync(set => set
                .SetProperty(video => video.ThumbnailContentType, (string?)null)
                .SetProperty(video => video.ThumbnailUpdatedAt, (DateTimeOffset?)null), cancellationToken);
        await db.PlatformVideoThumbnails.Where(item => item.VideoId == videoId).ExecuteDeleteAsync(cancellationToken);
    }
}
