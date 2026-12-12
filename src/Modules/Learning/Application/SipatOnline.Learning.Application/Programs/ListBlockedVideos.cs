using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Programs;

/// <summary>The videos the company of the request cannot use (see <see cref="BlockedVideos"/>).</summary>
public sealed class ListBlockedVideos(BlockedVideos blocked) : IUseCase<BlockedVideosQuery, IReadOnlySet<Guid>>
{
    public async Task<Result<IReadOnlySet<Guid>>> HandleAsync(BlockedVideosQuery command, CancellationToken cancellationToken) =>
        Result<IReadOnlySet<Guid>>.Success(await blocked.ListAsync(cancellationToken));
}
