using Microsoft.Extensions.Logging;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>What the dubs report, in the log of the dubs.</summary>
public sealed class DubLog(ILoggerFactory loggers) : IDubLog
{
    /// <summary>The category these lines always had, so the Aspire filters keep finding them.</summary>
    private const string Category = "SipatOnline.Learning.Infrastructure.Captions.VideoDubProcessor";

    private readonly ILogger logger = loggers.CreateLogger(Category);

    public void Dubbed(Guid videoId, string language, int characters) =>
        logger.LogInformation("Video {VideoId} got its dub in {Language} ({Characters} characters)", videoId, language, characters);

    public void NotDubbed(Guid videoId, string language, Exception exception) =>
        logger.LogWarning(exception, "Could not dub video {VideoId} in {Language}", videoId, language);

    public void PeopleHeard(Guid videoId, int people) =>
        logger.LogInformation("Heard {People} people speaking in video {VideoId}", people, videoId);

    public void PeopleNotTold(Guid videoId, Exception exception) =>
        logger.LogWarning(exception, "Could not tell the people of video {VideoId} apart: its dub has one voice", videoId);
}
