using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>The subtitles of a video for the operation to read or correct: the ones turned off come too.</summary>
public sealed class GetCaptionFile(IVideoCaptionReads captions) : IUseCase<CaptionFileQuery, CaptionFile>
{
    public async Task<Result<CaptionFile>> HandleAsync(CaptionFileQuery query, CancellationToken cancellationToken) =>
        await captions.VttAsync(query.VideoId, query.Language, includeDisabled: true, cancellationToken) is { Length: > 0 } vtt
            ? Result<CaptionFile>.Success(new CaptionFile(vtt))
            : VideoErrors.FileNotMade;
}
