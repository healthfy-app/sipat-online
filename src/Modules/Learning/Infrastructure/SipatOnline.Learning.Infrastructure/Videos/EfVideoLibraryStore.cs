using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Videos;

public sealed class EfVideoLibraryStore(PlatformDbContext db) : IVideoLibraryStore
{
    public async Task AddAsync(PlatformCourseVideo video, CancellationToken cancellationToken)
    {
        db.PlatformCourseVideos.Add(video.ToEntity());
        // a company's video is private to it from the same save that creates it
        if (PrivacyOf(video) is { } privacy) db.CompanyVideos.Add(privacy);
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<PlatformCourseVideo> AddExternalAsync(PlatformCourseVideo video, CancellationToken cancellationToken)
    {
        var entity = video.ToEntity();
        db.PlatformCourseVideos.Add(entity);
        var privacy = PrivacyOf(video);
        if (privacy is not null) db.CompanyVideos.Add(privacy);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return video;
        }
        catch (DbUpdateException exception) when (exception.IsUniqueViolation())
        {
            // another request registered the same link first: hand back that one
            db.Entry(entity).State = EntityState.Detached;
            if (privacy is not null) db.Entry(privacy).State = EntityState.Detached;
            // the link is unique on the whole platform: one another company has comes back with its owner, and the company's
            // use case refuses it without showing anything of it
            var existing = await db.PlatformCourseVideos.AsNoTracking().AcrossCompanies()
                .SingleOrDefaultAsync(item => item.Provider == entity.Provider && item.ExternalId == entity.ExternalId, cancellationToken);
            if (existing is null) throw;
            return existing.ToDomain();
        }
    }

    public async Task<bool> RenameAsync(Guid videoId, string title, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideos.Where(video => video.Id == videoId)
            .ExecuteUpdateAsync(set => set.SetProperty(video => video.Title, title), cancellationToken) > 0;

    public async Task<bool> HoldAsync(Guid videoId, CancellationToken cancellationToken) =>
        await db.PlatformCourseVideos
            .FromSqlInterpolated($"""SELECT * FROM learning."PlatformCourseVideos" WHERE "Id" = {videoId} FOR UPDATE""")
            .Select(video => video.Id).ToListAsync(cancellationToken) is [_];

    public async Task<bool> DeleteAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var video = await db.PlatformCourseVideos.SingleOrDefaultAsync(item => item.Id == videoId, cancellationToken);
        if (video is null) return false;
        db.PlatformCourseVideos.Remove(video);
        await db.SaveChangesAsync(cancellationToken);
        await ForgetAsync(videoId, cancellationToken);
        return true;
    }

    public async Task<bool> DeleteUploadingAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var deleted = await db.PlatformCourseVideos.Where(video => video.Id == videoId && video.Status == VideoRows.Uploading)
            .ExecuteDeleteAsync(cancellationToken) > 0;
        if (deleted) await ForgetAsync(videoId, cancellationToken);
        return deleted;
    }

    /// <summary>Whose it was and the assuntos it was in: the database does not take them with the video by itself.</summary>
    private async Task ForgetAsync(Guid videoId, CancellationToken cancellationToken)
    {
        await db.CompanyVideos.AcrossCompanies().Where(row => row.VideoId == videoId).ExecuteDeleteAsync(cancellationToken);
        await db.VideoSubjectLinks.Where(link => link.VideoId == videoId).ExecuteDeleteAsync(cancellationToken);
    }

    /// <summary>What makes a company's own video seen by it alone; null for the operation's.</summary>
    private static CompanyVideoEntity? PrivacyOf(PlatformCourseVideo video) =>
        video.OwnerTenantId is { } owner ? new CompanyVideoEntity { VideoId = video.Id, TenantId = owner } : null;
}
