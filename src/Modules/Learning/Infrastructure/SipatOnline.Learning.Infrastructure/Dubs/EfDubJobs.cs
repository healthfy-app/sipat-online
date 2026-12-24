using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>
/// The dub rows in PostgreSQL. What was found or added is followed until <see cref="SaveAsync"/>, which writes its
/// changes back to the tracked rows; only what changed is updated.
/// </summary>
public sealed class EfDubJobs(PlatformDbContext db) : IDubJobs
{
    private readonly Dictionary<(Guid VideoId, string Language), (VideoDub Dub, PlatformVideoDubEntity Row)> followed = [];

    public async Task<VideoDub?> FindAsync(Guid videoId, string language, CancellationToken cancellationToken)
    {
        if (followed.TryGetValue((videoId, language), out var known))
        {
            return known.Dub;
        }

        var row = await db.PlatformVideoDubs.SingleOrDefaultAsync(dub => dub.VideoId == videoId && dub.Language == language, cancellationToken);
        if (row is null)
        {
            return null;
        }

        var found = new VideoDub(row.VideoId, row.Language)
        {
            Status = row.Status,
            Error = row.Error,
            Attempts = row.Attempts,
            Speaker = row.Speaker,
            Voice = row.Voice,
            Characters = row.Characters,
            UpdatedAt = row.UpdatedAt,
            PrioritizedAt = row.PrioritizedAt
        };
        followed[(videoId, language)] = (found, row);
        return found;
    }

    public void Add(VideoDub dub)
    {
        var row = new PlatformVideoDubEntity { VideoId = dub.VideoId, Language = dub.Language };
        db.PlatformVideoDubs.Add(row);
        followed[(dub.VideoId, dub.Language)] = (dub, row);
    }

    public async Task SaveAsync(CancellationToken cancellationToken)
    {
        foreach (var (dub, row) in followed.Values)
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

        await db.SaveChangesAsync(cancellationToken);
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
}
