using System.Globalization;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Assignments;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Domain.Sipats;

namespace SipatOnline.Infrastructure.Learning;

public sealed class DayPreparation(PlatformDbContext db, IPlatformCourseCatalogStore catalog, CourseSnapshots snapshots, TimeProvider clock)
{
    /// <summary>Builds and checks every day before anything is touched, so a SIPAT is never delivered halfway.</summary>
    public async Task<Result<List<PlatformCourse>>> PrepareAsync(IReadOnlyList<ProgramDay> days, Guid? contentCourseId, CancellationToken token)
    {
        // build and check every day before touching anything, so a SIPAT is never delivered halfway
        var now = clock.GetUtcNow();
        // the games in the middle of each video: the training's own, or (a program, with no training) the models'
        var fromModels = contentCourseId is null
            ? await TrainingCheckpoints.FromModelsAsync(db, days.SelectMany(day => day.VideoIds ?? []).Distinct().ToArray(), token)
            : null;
        // where the video editor put each game of the training: after which of its videos (none: before the first one)
        var gamePlaces = new List<(Guid ModuleId, Guid? AfterVideoId)>();
        if (contentCourseId is { } placedIn)
        {
            var trainingVideos = await db.PlatformCourseVideoLinks.AsNoTracking().Where(link => link.CourseId == placedIn)
                .OrderBy(link => link.Position).Select(link => link.VideoId).ToListAsync(token);
            var links = await db.PlatformCourseModuleLinks.AsNoTracking().Where(link => link.CourseId == placedIn)
                .OrderBy(link => link.AfterVideoCount).ThenBy(link => link.Order).ToListAsync(token);
            foreach (var link in links)
                gamePlaces.Add((link.ModuleId, link.AfterVideoCount >= 1 && link.AfterVideoCount <= trainingVideos.Count
                    ? trainingVideos[link.AfterVideoCount - 1] : null));
        }
        var courses = new List<PlatformCourse>(days.Count);
        foreach (var day in days)
        {
            var isFirstDay = courses.Count == 0;
            // programs saved before days held videos come back without lists: say what to do instead of failing
            if (day.VideoIds is null || day.VideoIds.Count == 0)
                return DistributionErrors.Failure<List<PlatformCourse>>("learning.program_day_empty", $"O dia \"{day.Title}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");
            var videos = new List<PlatformCourseVideo>(day.VideoIds.Count);
            foreach (var videoId in day.VideoIds)
            {
                var video = await catalog.FindVideoAsync(videoId, token);
                if (video is null)
                    return DistributionErrors.Failure<List<PlatformCourse>>("learning.program_video_invalid", $"Um vídeo do dia \"{day.Title}\" não existe mais. Revise o programa.");
                var checkpoints = contentCourseId is { } courseId
                    ? await TrainingCheckpoints.InAsync(db, courseId, videoId, token)
                    : fromModels!.GetValueOrDefault(videoId) ?? [];
                videos.Add(video with { Checkpoints = checkpoints });
            }
            if (!CourseSnapshots.HasHouseVideo(videos))
                return DistributionErrors.Failure<List<PlatformCourse>>("learning.program_day_empty", $"O dia \"{day.Title}\" não tem vídeos. Abra o treinamento em Treinamentos, escolha um assunto para cada dia e salve.");
            // a game opens after the video of this day it was put after; one with no place here comes after the last video
            int AfterVideoCount(Guid gameId)
            {
                foreach (var place in gamePlaces.Where(place => place.ModuleId == gameId))
                {
                    if (place.AfterVideoId is not { } videoId)
                    {
                        if (isFirstDay) return 0;
                        continue;
                    }
                    for (var at = 0; at < day.VideoIds.Count; at++)
                        if (day.VideoIds[at] == videoId) return at + 1;
                }
                return videos.Count;
            }
            var placements = (day.GameIds ?? []).Select(gameId => new CourseModulePlacement(gameId, AfterVideoCount(gameId))).ToArray();
            var course = new PlatformCourse(day.Id, day.Title, day.Subject, now, PlatformCourseStatus.Published, true, videos, placements);
            var snapshot = await snapshots.CreateSnapshotAsync(course, token);
            if (!snapshot.IsSuccess) return Result<List<PlatformCourse>>.Failure(snapshot.Error);
            courses.Add(course);
        }
        return Result<List<PlatformCourse>>.Success(courses);
    }
}
