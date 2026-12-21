using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>Starts the lease of a job this instance claimed (see <see cref="VideoConversionLease"/>).</summary>
public sealed class ConversionLeases(
    IServiceScopeFactory scopes,
    VideoConversionInstance instance,
    VideoConversionOptions options,
    TimeProvider clock,
    ILogger<VideoConversionProcessor> logger)
{
    public TimeSpan Duration => options.LeaseDuration;

    public VideoConversionLease Start(Guid jobId) =>
        VideoConversionLease.Start(scopes, jobId, instance.Id, options, clock, logger);
}
