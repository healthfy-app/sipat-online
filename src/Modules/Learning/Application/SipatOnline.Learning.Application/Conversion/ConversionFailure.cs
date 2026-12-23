using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Conversion;

/// <summary>
/// A conversion that failed: the job fails, and a new upload with it, only while the job's fence still holds. A video
/// that was already ready (a reconversion) stays online as it was. The video keeps what whoever sent it reads; the job
/// keeps the technical reason too. Never throws at the worker.
/// </summary>
public sealed class ConversionFailure(
    IApplicationUnitOfWork unitOfWork,
    IConversionJobs jobs,
    IConvertedVideos videos,
    ConversionSources sources,
    IConversionLog log,
    TimeProvider clock)
{
    private const int VideoErrorLength = 500;
    private const int JobErrorLength = 2000;

    public async Task FailAsync(Guid jobId, Guid videoId, ConversionError error, JobFence fence)
    {
        try
        {
            await using var transaction = await unitOfWork.BeginTransactionAsync(CancellationToken.None);
            if (!await jobs.FailAsync(jobId, Truncate(error.Whole, JobErrorLength), clock.GetUtcNow(), fence, CancellationToken.None))
            {
                // Another worker owns the job now; the video and its source are its business.
                log.FailureNotRecorded(videoId);
                return;
            }

            await videos.FailUploadAsync(videoId, Truncate(error.Text, VideoErrorLength), CancellationToken.None);
            await transaction.CommitAsync(CancellationToken.None);
            await sources.DiscardAsync(videoId);
        }
        catch (Exception exception)
        {
            log.FailureNotSaved(videoId, exception);
        }
    }

    private static string Truncate(string text, int length) =>
        text.Length <= length ? text : text[..length];
}
