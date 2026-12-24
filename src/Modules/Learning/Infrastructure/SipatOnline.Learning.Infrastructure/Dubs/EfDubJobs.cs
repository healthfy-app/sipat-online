using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>The dubs in PostgreSQL.</summary>
public sealed class EfDubJobs(PlatformDbContext db) : IDubJobs
{
    private readonly FollowedRows<PlatformVideoDubEntity, VideoDub> followed = new(Read, Write);

    public async Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (followed.Find(videoId, language) is { } known) return known;

        var row = await db.PlatformVideoDubs.SingleOrDefaultAsync(dub => dub.VideoId == videoId && dub.Language == language, cancellationToken);
        return row is null ? null : followed.Follow(videoId, language, row);
    }

    public void Add(VideoDub dub)
    {
        var row = new PlatformVideoDubEntity { VideoId = dub.VideoId, Language = dub.Language };
        db.PlatformVideoDubs.Add(row);
        followed.Follow(dub.VideoId, dub.Language, dub, row);
    }

    public Task SaveAsync(CancellationToken cancellationToken)
    {
        followed.WriteBack();
        return db.SaveChangesAsync(cancellationToken);
    }

    public Task<bool> VideoExistsAsync(Guid videoId, CancellationToken cancellationToken) =>
        db.PlatformCourseVideos.AnyAsync(video => video.Id == videoId, cancellationToken);

    public async Task<AskedDub?> AskedAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        await db.PlatformVideoDubs.AsNoTracking()
            .Where(dub => dub.VideoId == videoId && dub.Language == language)
            .Select(dub => new { dub.Voice, dub.UpdatedAt })
            .SingleOrDefaultAsync(cancellationToken) is { } asked
            ? new AskedDub(DubVoices.Kept(asked.Voice), asked.UpdatedAt)
            : null;

    public Task<bool> HasAudioAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        db.PlatformVideoDubs.AsNoTracking().AnyAsync(dub => dub.VideoId == videoId && dub.Language == language && dub.Speaker != null, cancellationToken);

    public Task<string?> SubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        db.PlatformVideoCaptions.AsNoTracking()
            .Where(caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null)
            .Select(caption => caption.Vtt)
            .SingleOrDefaultAsync(cancellationToken);

    public Task<bool> HasSubtitlesAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        db.PlatformVideoCaptions.AnyAsync(
            caption => caption.VideoId == videoId && caption.Language == language && caption.Vtt != null, cancellationToken);

    private static VideoDub Read(PlatformVideoDubEntity row) => VideoDub.Kept(row.VideoId, row.Language, new KeptDub(
        row.Status, row.Error, row.Attempts, row.Speaker, row.Voice, row.Characters, row.UpdatedAt, row.PrioritizedAt));

    private static void Write(VideoDub dub, PlatformVideoDubEntity row)
    {
        row.Status = dub.Status;
        row.Error = dub.Error;
        row.Attempts = dub.Attempts;
        row.Speaker = dub.Speaker;
        row.Voice = dub.Voice;
        row.Characters = dub.Characters;
        row.UpdatedAt = dub.UpdatedAt;
        row.PrioritizedAt = dub.PrioritizedAt;
    }
}
