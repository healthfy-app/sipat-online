using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.CompanyVideos;

/// <summary>The preview, in the training editor, of a video the company can use. One it cannot use is as if it did not exist.</summary>
public sealed class GetUsableVideoFile(BlockedVideos blocked, CatalogAccessGrant grant, IUseCase<GetVideoFileQuery, VideoDelivery> file)
    : IUseCase<GetUsableVideoFileQuery, VideoDelivery>
{
    public async Task<Result<VideoDelivery>> HandleAsync(GetUsableVideoFileQuery query, CancellationToken cancellationToken)
    {
        if ((await blocked.ListAsync(cancellationToken)).Contains(query.VideoId)) return VideoErrors.NotFound;
        grant.Grant(CatalogPermission.WatchVideo, query.VideoId);
        return await file.HandleAsync(new GetVideoFileQuery(query.VideoId, query.Quality, query.ThroughServer), cancellationToken);
    }
}
