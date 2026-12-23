using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application;

namespace SipatOnline.Infrastructure.Learning;

public sealed class DevelopmentCatalogVideoProvider(PlatformDbContext db, DevelopmentSampleVideoProvider samples)
    : IVideoPlaybackProvider
{
    public async Task<Result<PlaybackSession>> CreateSessionAsync(
        string reference, Guid participantId, Guid lessonId, CancellationToken token)
    {
        if (LessonReference.TryParseExternal(reference, out var provider, out var externalId))
        {
            var name = provider.ToString();
            var external = await db.PlatformCourseVideos.AsNoTracking()
                .SingleOrDefaultAsync(item => item.Provider == name && item.ExternalId == externalId, token);
            if (external is null || external.DurationMilliseconds <= 0)
                return PlaybackErrors.VideoNotFound;
            return await samples.CreateLocalSession(string.Empty, string.Empty, external.DurationMilliseconds, participantId, lessonId, []);
        }
        if (!reference.StartsWith("catalog:", StringComparison.Ordinal))
            return await samples.CreateSessionAsync(reference, participantId, lessonId, token);
        if (!Guid.TryParse(reference["catalog:".Length..], out var videoId))
            return PlaybackErrors.ReferenceInvalid;
        var video = await db.PlatformCourseVideos.AsNoTracking().SingleOrDefaultAsync(item => item.Id == videoId, token);
        if (video is null)
            return PlaybackErrors.VideoNotFound;
        if (video.Status != nameof(SipatOnline.Learning.Application.Catalog.PlatformVideoStatus.Ready))
            return CatalogVideoPlaybackProvider.NotReady();
        var url = $"/api/learning/lessons/{lessonId:D}/media";
        var sources = new List<PlaybackSource>(3);
        if (video.HasFhd1080) sources.Add(new($"{url}?quality=1080p", "1080p"));
        sources.Add(new(url, video.HasSd480 || video.HasFhd1080 ? "720p" : null));
        if (video.HasSd480) sources.Add(new($"{url}?quality=480p", "480p"));
        return await samples.CreateLocalSession(
            url, video.ContentType, video.DurationMilliseconds, participantId, lessonId, sources);
    }
}
