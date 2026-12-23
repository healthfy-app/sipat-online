using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>The door of the conversion for whoever receives an upload: its original is kept, queued, and the worker woken.</summary>
public sealed class UploadedVideoConversion(
    IConversionJobs jobs, IVideoSourceStore sources, VideoConversionSignal signal, ConversionSettings settings, TimeProvider clock)
    : IVideoConversionQueue
{
    public bool IsEnabled => settings.Enabled;

    public Task<Result<StoredPlatformVideo>> SaveSourceAsync(
        Guid videoId, Stream content, string contentType, long declaredSize, CancellationToken cancellationToken) =>
        sources.SaveAsync(videoId, content, contentType, declaredSize, cancellationToken);

    public Task EnqueueAsync(Guid videoId, CancellationToken cancellationToken) =>
        jobs.EnqueueAsync(videoId, clock.GetUtcNow(), cancellationToken);

    public void Wake() => signal.Notify();

    public Task DiscardSourceAsync(Guid videoId, CancellationToken cancellationToken) => sources.DeleteAsync(videoId, cancellationToken);
}
