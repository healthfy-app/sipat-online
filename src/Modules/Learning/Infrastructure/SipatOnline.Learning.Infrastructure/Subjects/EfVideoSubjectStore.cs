using Microsoft.EntityFrameworkCore;
using SipatOnline.Learning.Application.Subjects;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Subjects;

public sealed class EfVideoSubjectStore(PlatformDbContext db) : IVideoSubjectStore
{
    public async Task<IReadOnlyList<VideoSubjects>> ListAsync(CancellationToken cancellationToken) =>
        (await db.VideoSubjectLinks.AsNoTracking().ToListAsync(cancellationToken)).GroupBy(link => link.VideoId)
        .Select(video => new VideoSubjects(video.Key, [.. video.Select(link => link.SubjectId)])).ToArray();

    public async Task SetAsync(VideoSubjects subjects, CancellationToken cancellationToken)
    {
        var current = await db.VideoSubjectLinks.Where(link => link.VideoId == subjects.VideoId).ToListAsync(cancellationToken);
        db.VideoSubjectLinks.RemoveRange(current.Where(link => !subjects.SubjectIds.Contains(link.SubjectId)));
        db.VideoSubjectLinks.AddRange(subjects.SubjectIds.Except(current.Select(link => link.SubjectId))
            .Select(subjectId => new VideoSubjectLinkEntity { SubjectId = subjectId, VideoId = subjects.VideoId }));
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task ChangeAsync(BulkVideoChange change, CancellationToken cancellationToken)
    {
        var videos = await db.PlatformCourseVideos.Where(video => change.VideoIds.Contains(video.Id)).Select(video => video.Id).ToListAsync(cancellationToken);
        var links = await db.VideoSubjectLinks.Where(link => videos.Contains(link.VideoId)).ToListAsync(cancellationToken);
        db.VideoSubjectLinks.RemoveRange(links.Where(link => change.Remove.Contains(link.SubjectId)));
        db.VideoSubjectLinks.AddRange(
            from videoId in videos
            from subjectId in change.Add
            where !links.Any(link => link.VideoId == videoId && link.SubjectId == subjectId)
            select new VideoSubjectLinkEntity { SubjectId = subjectId, VideoId = videoId });
        await db.SaveChangesAsync(cancellationToken);
    }
}
