using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>How far the subtitles of the library are, for the panel of the video library.</summary>
public sealed class GetCaptionProgress(IVideoCaptionReads captions) : IUseCase<CaptionProgressQuery, VideoCaptionProgress>
{
    public async Task<Result<VideoCaptionProgress>> HandleAsync(CaptionProgressQuery query, CancellationToken cancellationToken) =>
        Result<VideoCaptionProgress>.Success(await captions.ProgressAsync(cancellationToken));
}
