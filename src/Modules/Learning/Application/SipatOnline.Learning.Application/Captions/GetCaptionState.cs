using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Where the subtitles, the translations and the dubs of one video stand.</summary>
public sealed class GetCaptionState(IVideoCaptionReads captions) : IUseCase<CaptionStateQuery, VideoCaptionState>
{
    public async Task<Result<VideoCaptionState>> HandleAsync(CaptionStateQuery query, CancellationToken cancellationToken) =>
        Result<VideoCaptionState>.Success(await captions.StateAsync(query.VideoId, cancellationToken));
}
