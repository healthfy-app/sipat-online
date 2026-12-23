using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Videos;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>Hands the upload to the <see cref="IVideoSourceStore"/> and queues it in <c>learning."VideoConversionJobs"</c>.</summary>
public sealed class EfVideoConversionQueue(
    PlatformDbContext db,
    VideoConversionOptions options,
    IVideoSourceStore sourceStore,
    VideoConversionSignal signal,
    TimeProvider clock) : IVideoConversionQueue
{
    public bool IsEnabled => options.Enabled;

    public Task<Result<StoredPlatformVideo>> SaveSourceAsync(
        Guid videoId,
        Stream content,
        string contentType,
        long declaredSize,
        CancellationToken cancellationToken) =>
        sourceStore.SaveAsync(videoId, content, contentType, declaredSize, cancellationToken);

    public async Task EnqueueAsync(Guid videoId, CancellationToken cancellationToken)
    {
        db.VideoConversionJobs.Add(new VideoConversionJobEntity
        {
            Id = Guid.NewGuid(),
            VideoId = videoId,
            Status = VideoConversionJobEntity.Pending,
            CreatedAt = clock.GetUtcNow()
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public void Wake() => signal.Notify();

    public Task DiscardSourceAsync(Guid videoId, CancellationToken cancellationToken) =>
        sourceStore.DeleteAsync(videoId, cancellationToken);
}
