using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Infrastructure.Persistence.Learning.Distribution;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Distribution;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>
/// Ties each track of the demonstration to the course it came from, as a delivery does, and puts every game in the first
/// course of the companies.
/// </summary>
public sealed class DemoActivities(PlatformDbContext db, ICourseReads catalog, CourseSnapshots snapshots, ILogger<DemoActivities> logger)
{
    private const int CheckpointMilliseconds = 2000;

    public async Task PlaceAsync(IReadOnlyList<Guid> games, CancellationToken token)
    {
        var companies = await db.Tenants.Where(item => item.Key.EndsWith(DemoCompany.KeyEnding)).Select(item => item.Id).ToArrayAsync(token);
        foreach (var companyId in companies)
        {
            var placed = false;
            foreach (var course in DemoCourses.All) placed |= await PlaceAsync(companyId, course, placed ? [] : games, token);
        }
    }

    /// <summary>False when the track has nothing to tie: no revision, or no course of the library.</summary>
    private async Task<bool> PlaceAsync(Guid companyId, DemoCourse demo, IReadOnlyList<Guid> games, CancellationToken token)
    {
        var trackId = DemoIds.Track(companyId, demo);
        var track = await db.LearningTracks.OfCompany(companyId).SingleOrDefaultAsync(item => item.Id == trackId, token);
        if (track?.CurrentRevisionId is not { } revisionId) return false;
        if (await db.LearningContentSnapshots.AnyAsync(item => item.RevisionId == revisionId, token)) return true;
        if (await catalog.FindAsync(DemoIds.Course(demo), token) is not { } course) return false;

        var videos = await db.LearningLessons.OfCompany(companyId).Where(item => item.RevisionId == revisionId)
            .Select(item => item.ProviderAssetReference).ToListAsync(token);
        if (videos.Count == 0 || videos.Exists(video => video != DemoVideo.Reference) || course.Videos is not [var only] || only.Id != DemoVideo.Id)
        {
            logger.LogWarning("Demo track {TrackId} has customized media; automatic source mapping was not applied.", track.Id);
            return true;
        }

        if (games.Count > 0 && course.Modules.Count == 0) course = await AddGamesAsync(course.Id, games, token);
        await SnapshotAsync(track, revisionId, course, videos.Count, token);
        return true;
    }

    private async Task<PlatformCourse> AddGamesAsync(Guid courseId, IReadOnlyList<Guid> games, CancellationToken token)
    {
        var course = await db.PlatformCourses.SingleAsync(item => item.Id == courseId, token);
        course.GamificationEnabled = true;
        db.PlatformCourseModuleLinks.AddRange(games.Select((game, index) => new PlatformCourseModuleLinkEntity
        {
            Id = Guid.NewGuid(),
            CourseId = courseId,
            ModuleId = game,
            Order = index,
            AfterVideoCount = 1
        }));
        if (!await db.PlatformVideoCheckpoints.AnyAsync(item => item.CourseId == courseId && item.VideoId == DemoVideo.Id, token))
            db.PlatformVideoCheckpoints.Add(new PlatformVideoCheckpointEntity
            {
                Id = DemoIds.VideoCheckpoint,
                CourseId = courseId,
                VideoId = DemoVideo.Id,
                ModuleId = games[0],
                TimeMilliseconds = CheckpointMilliseconds
            });
        await db.SaveChangesAsync(token);
        return (await catalog.FindAsync(courseId, token))!;
    }

    /// <summary>What the course is at this moment, kept with the revision. Every lesson plays the one video of the course.</summary>
    private async Task SnapshotAsync(LearningTrackEntity track, Guid revisionId, PlatformCourse course, int lessons, CancellationToken token)
    {
        var snapshot = (await snapshots.CreateSnapshotAsync(course, token)).OrThrow();
        var video = new SnapshotVideo(course.Videos[0].Id, course.Videos[0].Checkpoints);
        var cover = course.CoverContentType is null ? null
            : await db.PlatformCourseCovers.AsNoTracking().Where(item => item.CourseId == course.Id).Select(item => item.Data).SingleOrDefaultAsync(token);
        track.SourceCourseId = course.Id;
        db.LearningContentSnapshots.Add(new LearningContentSnapshotEntity
        {
            RevisionId = revisionId,
            TenantId = track.TenantId,
            SourceCourseId = course.Id,
            ContentJson = JsonSerializer.Serialize(snapshot with { Videos = [.. Enumerable.Repeat(video, lessons)] }, SnapshotJson.Options),
            CoverData = cover,
            CoverContentType = cover is null ? null : course.CoverContentType
        });
    }
}
