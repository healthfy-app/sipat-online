using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The video file of the lesson, in the version the player asks for.</summary>
public sealed class GetLessonVideo(LessonAccess access, IPlatformCourseVideoStorage storage, VideoLinkOptions options) : IUseCase<LessonVideoQuery, VideoDelivery>
{
    public async Task<Result<VideoDelivery>> HandleAsync(LessonVideoQuery query, CancellationToken cancellationToken)
    {
        if (VideoRenditions.FromQuality(query.Quality) is not { } rendition) return VideoErrors.FileNotMade;
        var found = await access.MediaAsync(query.LessonId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var media = found.Value;
        if ((rendition == VideoRendition.Sd480 && !media.HasSd480) || (rendition == VideoRendition.Fhd1080 && !media.HasFhd1080))
            return VideoErrors.FileNotMade;

        // the player did not reach the storage (a blocked or filtered network): the same file, after the same checks, comes through the API
        var link = query.ThroughServer
            ? null
            : await storage.GetPlaybackUrlAsync(media.VideoId, rendition, options.Lesson, cancellationToken);
        return Result<VideoDelivery>.Success(new VideoDelivery(media.VideoId, rendition, media.ContentType, link, query.ThroughServer));
    }
}
