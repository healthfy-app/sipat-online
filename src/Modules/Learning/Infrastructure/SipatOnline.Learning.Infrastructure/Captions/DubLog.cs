using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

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
}
