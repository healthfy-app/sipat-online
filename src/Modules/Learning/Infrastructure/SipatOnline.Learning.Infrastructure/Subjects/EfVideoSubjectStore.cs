using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Subjects;

public sealed class EfVideoSubjectStore(PlatformDbContext db) : IVideoSubjectStore
{
    public Task<IReadOnlyList<VideoSubjects>> ListAsync(CancellationToken cancellationToken) => ReadAsync(db.VideoSubjectLinks, cancellationToken);

    public Task<IReadOnlyList<VideoSubjects>> OfVideosAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken)
    {
        var asked = videoIds.ToArray();
        return ReadAsync(db.VideoSubjectLinks.Where(link => asked.Contains(link.VideoId)), cancellationToken);
    }

    private static async Task<IReadOnlyList<VideoSubjects>> ReadAsync(IQueryable<VideoSubjectLinkEntity> links, CancellationToken cancellationToken) =>
        (await links.AsNoTracking().ToListAsync(cancellationToken)).GroupBy(link => link.VideoId)
        .Select(video => new VideoSubjects(video.Key, [.. video.Select(link => link.SubjectId)])).ToArray();

    public async Task<IReadOnlyList<ChangedVideo>> ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        var videos = await db.PlatformCourseVideos.Where(video => change.VideoIds.Contains(video.Id)).Select(video => video.Id).ToListAsync(cancellationToken);
        var links = await db.VideoSubjectLinks.Where(link => videos.Contains(link.VideoId)).ToListAsync(cancellationToken);
        var changed = change.On(videos, links.ToLookup(link => link.VideoId, link => link.SubjectId));
        var kept = links.ToDictionary(link => (link.VideoId, link.SubjectId));
        db.VideoSubjectLinks.RemoveRange(changed.SelectMany(video => video.Removed, (video, subjectId) => kept[(video.VideoId, subjectId)]));
        db.VideoSubjectLinks.AddRange(changed.SelectMany(
            video => video.Added, (video, subjectId) => new VideoSubjectLinkEntity { SubjectId = subjectId, VideoId = video.VideoId }));
        await db.SaveChangesAsync(cancellationToken);
        return changed;
    }
}
