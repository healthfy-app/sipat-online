using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>Every video of the queue with its state and error, for the breakdown of the subtitles panel.</summary>
public sealed class ListVideoCaptions(IVideoCaptionReads captions) : IUseCase<ListVideoCaptionsQuery, IReadOnlyList<VideoCaptionItem>>
{
    public async Task<Result<IReadOnlyList<VideoCaptionItem>>> HandleAsync(ListVideoCaptionsQuery query, CancellationToken cancellationToken) =>
        Result<IReadOnlyList<VideoCaptionItem>>.Success(await captions.ListAsync(cancellationToken));
}
