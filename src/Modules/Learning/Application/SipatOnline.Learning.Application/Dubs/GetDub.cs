using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Application.Videos.Playing;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The dubbed sound of a video, for the operation to listen to.</summary>
public sealed class GetDub(DubDelivery dubs, VideoLinkOptions options) : IUseCase<GetDubQuery, VideoDelivery>
{
    public Task<Result<VideoDelivery>> HandleAsync(GetDubQuery query, CancellationToken cancellationToken) =>
        dubs.OfAsync(query.VideoId, query.Language, options.Preview, query.ThroughServer, cancellationToken);
}
