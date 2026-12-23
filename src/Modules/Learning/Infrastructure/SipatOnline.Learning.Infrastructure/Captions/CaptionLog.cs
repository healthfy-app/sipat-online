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

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>What the subtitles queue reports, in the log of the subtitles.</summary>
public sealed class CaptionLog(ILoggerFactory loggers) : ICaptionLog
{
    /// <summary>The category these lines always had, so the Aspire filters keep finding them.</summary>
    private const string Making = "SipatOnline.Learning.Infrastructure.Captions.VideoCaptionPipeline";

    private readonly ILogger making = loggers.CreateLogger(Making);
    private readonly ILogger queue = loggers.CreateLogger<VideoCaptionWorker>();

    public void Captioned(Guid videoId, bool hasSpeech) =>
        making.LogInformation(hasSpeech ? "Video {VideoId} got its subtitles" : "Video {VideoId} has no speech to caption", videoId);

    public void NotCaptioned(Guid videoId, Exception exception) =>
        making.LogWarning(exception, "Could not caption video {VideoId}", videoId);

    public void Translated(Guid videoId, string language) =>
        making.LogInformation("Video {VideoId} got its subtitles in {Language}", videoId, language);

    public void NotTranslated(Guid videoId, string language, Exception exception) =>
        making.LogWarning(exception, "Could not translate the subtitles of video {VideoId} to {Language}", videoId, language);

    public void Held(DateTimeOffset resumeAt, bool daily) =>
        queue.LogWarning(
            daily
                ? "Workers AI: the free allocation of the day is used up; subtitles, translations and dubs wait until {ResumeAt}"
                : "Workers AI: too many requests; subtitles, translations and dubs wait until {ResumeAt}",
            resumeAt);
}
