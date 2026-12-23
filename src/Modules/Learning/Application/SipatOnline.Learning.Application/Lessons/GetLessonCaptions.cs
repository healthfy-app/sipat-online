using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Lessons;

/// <summary>The subtitles of the lesson's video in one language.</summary>
public sealed class GetLessonCaptions(LessonAccess access, IVideoCaptionReads captions) : IUseCase<LessonCaptionsQuery, CaptionFile>
{
    public async Task<Result<CaptionFile>> HandleAsync(LessonCaptionsQuery query, CancellationToken cancellationToken)
    {
        var media = await access.MediaAsync(query.LessonId, cancellationToken);
        if (!media.IsSuccess) return media.Error;
        return await captions.VttAsync(media.Value.VideoId, query.Language, includeDisabled: false, cancellationToken) is { Length: > 0 } vtt
            ? Result<CaptionFile>.Success(new CaptionFile(vtt))
            : VideoErrors.FileNotMade;
    }
}
