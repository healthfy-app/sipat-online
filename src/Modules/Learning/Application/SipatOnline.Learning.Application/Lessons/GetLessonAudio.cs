using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The dubbed sound of the lesson's video in one language.</summary>
public sealed class GetLessonAudio(LessonAccess access, DubDelivery dubs, VideoLinkOptions options) : IUseCase<LessonAudioQuery, VideoDelivery>
{
    public async Task<Result<VideoDelivery>> HandleAsync(LessonAudioQuery query, CancellationToken cancellationToken)
    {
        // a language no video is dubbed in has nothing to say about the lesson
        if (DubLanguages.RenditionOf(query.Language) is null) return VideoErrors.FileNotMade;
        var media = await access.MediaAsync(query.LessonId, cancellationToken);
        return media.IsSuccess
            ? await dubs.OfAsync(media.Value.VideoId, query.Language, options.LessonAudio, query.ThroughServer, cancellationToken)
            : media.Error;
    }
}
