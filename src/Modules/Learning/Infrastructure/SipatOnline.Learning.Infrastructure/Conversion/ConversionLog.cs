using Microsoft.Extensions.Logging;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>What the conversion use cases report, in the log of the conversion.</summary>
public sealed class ConversionLog(ILogger<VideoConversionProcessor> logger) : IConversionLog
{
    public void FailureNotRecorded(Guid videoId) =>
        logger.LogWarning("The failed conversion of video {VideoId} was not recorded: the job is no longer this worker's", videoId);

    public void FailureNotSaved(Guid videoId, Exception exception) =>
        logger.LogError(exception, "Could not record the failed conversion of video {VideoId}", videoId);

    public void SourceKept(Guid videoId, Exception exception) =>
        logger.LogWarning(exception, "Could not delete the original of video {VideoId}", videoId);

    public void NotQueued(Guid videoId) =>
        logger.LogWarning("Video {VideoId} has no file in the storage; it was not queued", videoId);
}
