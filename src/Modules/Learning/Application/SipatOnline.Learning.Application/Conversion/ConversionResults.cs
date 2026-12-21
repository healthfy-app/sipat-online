using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>What a conversion reads before it starts and records once its versions are stored.</summary>
public sealed class ConversionResults(
    IApplicationUnitOfWork unitOfWork,
    IConversionJobs jobs,
    IConvertedVideos videos,
    IPlatformCourseVideoStorage storage,
    ConversionSources sources,
    TimeProvider clock)
{
    public const string DeletedBefore = "O vídeo foi excluído antes da conversão.";

    public const string DeletedDuring = "O vídeo foi excluído durante a conversão.";

    /// <summary>Whether the video is already online (it only gains the 480p, see <see cref="RenditionPlan"/>); null when it was deleted.</summary>
    public Task<bool?> IsReadyAsync(Guid videoId, CancellationToken cancellationToken) =>
        videos.IsReadyAsync(videoId, cancellationToken);

    /// <summary>
    /// The job is done and the video has its versions, together. A job taken over by another worker records nothing
    /// (the new owner writes the same versions); a video deleted meanwhile leaves no files behind. A picture someone
    /// chose for the video stays; only a video without one gains <paramref name="poster"/>. The original goes once it
    /// is recorded.
    /// </summary>
    public async Task<ConversionEnd> RecordAsync(
        ClaimedConversionJob job, RenditionPlan plan, ConvertedVideo? converted, byte[]? poster, CancellationToken cancellationToken)
    {
        var videoId = job.VideoId;
        bool updated;
        await using (var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken))
        {
            if (!await jobs.FinishAsync(job.JobId, clock.GetUtcNow(), cancellationToken))
            {
                return ConversionEnd.Lost;
            }

            updated = plan.AddsSd480Only
                ? await videos.AddSd480Async(videoId, cancellationToken)
                : await videos.MarkConvertedAsync(videoId, converted ?? throw new ArgumentNullException(nameof(converted)), cancellationToken);
            if (updated)
            {
                if (poster is not null)
                {
                    await videos.SetPosterIfNoneAsync(videoId, poster, clock.GetUtcNow(), cancellationToken);
                }

                await transaction.CommitAsync(cancellationToken);
            }

            // not updated: undone when the transaction is left, so the job stays this worker's, to be failed by it
        }

        if (!updated)
        {
            // deleted while converting: no orphan files behind
            await storage.DeleteAsync(videoId, cancellationToken);
            return ConversionEnd.Deleted;
        }

        await sources.DiscardAsync(videoId);
        return ConversionEnd.Converted;
    }
}
