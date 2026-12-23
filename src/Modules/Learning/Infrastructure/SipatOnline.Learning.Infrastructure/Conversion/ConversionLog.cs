using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>What the conversion reports, in the log of the conversion.</summary>
public sealed class ConversionLog(ILoggerFactory loggers, VideoConversionInstance instance) : IConversionLog, IConversionRunLog, ILeaseLog
{
    /// <summary>The category these lines always had, so the Aspire filters keep finding them.</summary>
    public const string Category = "SipatOnline.Learning.Infrastructure.Conversion.VideoConversionProcessor";

    private readonly ILogger logger = loggers.CreateLogger(Category);

    public void FailureNotRecorded(Guid videoId) =>
        logger.LogWarning("The failed conversion of video {VideoId} was not recorded: the job is no longer this worker's", videoId);

    public void FailureNotSaved(Guid videoId, Exception exception) =>
        logger.LogError(exception, "Could not record the failed conversion of video {VideoId}", videoId);

    public void SourceKept(Guid videoId, Exception exception) =>
        logger.LogWarning(exception, "Could not delete the original of video {VideoId}", videoId);

    public void NotQueued(Guid videoId) =>
        logger.LogWarning("Video {VideoId} has no file in the storage; it was not queued", videoId);

    public void Converted(Guid videoId, RenditionPlan plan)
    {
        if (plan.AddsSd480Only)
        {
            logger.LogInformation("Video {VideoId} gained its 480p; its 720p was left untouched", videoId);
        }
        else
        {
            logger.LogInformation(
                plan.MakesFhd1080 ? "Video {VideoId} converted to 1080p, 720p and 480p" : "Video {VideoId} converted to 720p and 480p (its original is 720 lines or less)",
                videoId);
        }
    }

    public void NotConverted(Guid videoId, string error) =>
        logger.LogWarning("Conversion of video {VideoId} failed: {Error}", videoId, error);

    public void Broke(Guid videoId, Exception exception) =>
        logger.LogError(exception, "Conversion of video {VideoId} failed", videoId);

    public void TakenOver(ClaimedConversionJob job) =>
        logger.LogWarning(
            "Conversion of video {VideoId} stopped: job {JobId} was taken over by another worker; nothing was recorded", job.VideoId, job.JobId);

    public void NotReturned(Guid videoId, Exception exception) =>
        logger.LogWarning(exception, "Could not return the conversion of video {VideoId} to the queue", videoId);

    public void NoLongerOwned(Guid jobId) =>
        logger.LogWarning("Video conversion job {JobId} is no longer owned by {Instance}; stopping it", jobId, instance.Id);

    public void Expired(Guid jobId, Exception exception) =>
        logger.LogError(exception, "The lease of video conversion job {JobId} expired before it could be renewed; stopping it", jobId);

    public void NotRenewed(Guid jobId, Exception exception) =>
        logger.LogWarning(exception, "Could not renew the lease of video conversion job {JobId}; trying again", jobId);
}
