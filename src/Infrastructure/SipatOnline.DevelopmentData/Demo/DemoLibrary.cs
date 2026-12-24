using Microsoft.EntityFrameworkCore;
using SipatOnline.DevelopmentData.Videos;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Learning.Catalog;
using SipatOnline.Infrastructure.Persistence.Learning.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.DevelopmentData.Demo;

/// <summary>The library of the operation in the demonstration: the courses of the public page, all with the same video.</summary>
public sealed class DemoLibrary(PlatformDbContext db, PublicSampleVideos samples, DemoPresentationOptions options, TimeProvider clock)
{
    public async Task EnsureAsync(CancellationToken token)
    {
        var now = clock.GetUtcNow();
        if (!await db.PlatformCourseVideos.AnyAsync(video => video.Id == DemoVideo.Id, token))
        {
            var video = samples.Get(DemoVideo.Reference);
            db.PlatformCourseVideos.Add(new PlatformCourseVideoEntity
            {
                Id = DemoVideo.Id,
                Title = "Vídeo único de demonstração (reutilizado em todos os treinamentos)",
                ContentType = video.ContentType,
                SizeBytes = options.VideoSizeBytes,
                DurationMilliseconds = video.DurationMilliseconds,
                CreatedAt = now
            });
        }

        foreach (var course in DemoCourses.All)
        {
            var id = DemoIds.Course(course);
            if (await db.PlatformCourses.AnyAsync(item => item.Id == id, token)) continue;
            db.PlatformCourses.Add(new PlatformCourseEntity
            {
                Id = id,
                CreatedAt = now,
                Title = course.Title,
                Description = $"Opção {course.Option} · {course.Lessons.Length} aulas\nConteúdo de demonstração; todas as aulas reutilizam o mesmo vídeo.",
                Status = (int)PlatformCourseStatus.Published
            });
            db.PlatformCourseVideoLinks.Add(new PlatformCourseVideoLinkEntity { CourseId = id, VideoId = DemoVideo.Id, Position = 0 });
        }

        await db.SaveChangesAsync(token);
    }
}
