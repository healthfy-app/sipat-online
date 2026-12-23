using System.Globalization;
using Microsoft.EntityFrameworkCore;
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

/// <summary>Tells what a video or sound file is like, with ffprobe. Null when it cannot tell.</summary>
public sealed class FfmpegProbe(VideoConversionOptions options)
{
    public async Task<long?> DurationMillisecondsAsync(string path, CancellationToken cancellationToken)
    {
        var run = await AskAsync(["-v", "error", "-show_entries", "format=duration", "-of", "csv=p=0", path], cancellationToken);
        if (run is not { ExitCode: 0 } ||
            !double.TryParse(run.Output.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out var seconds) ||
            double.IsNaN(seconds) || double.IsInfinity(seconds) || seconds <= 0)
        {
            return null;
        }

        return (long)Math.Round(seconds * 1000, MidpointRounding.AwayFromZero);
    }

    /// <summary>How many lines tall the first video stream is.</summary>
    public async Task<int?> LinesAsync(string path, CancellationToken cancellationToken)
    {
        var run = await AskAsync(
            ["-v", "error", "-select_streams", "v:0", "-show_entries", "stream=height", "-of", "csv=p=0", path], cancellationToken);
        // Some files list the field twice (side data); the first number is the stream's.
        var first = run?.Output.Split(['\n', '\r', ','], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).FirstOrDefault();
        return run is { ExitCode: 0 } && int.TryParse(first, NumberStyles.Integer, CultureInfo.InvariantCulture, out var lines) && lines > 0
            ? lines
            : null;
    }

    /// <summary>One question to ffprobe; null when it could not even run.</summary>
    private async Task<ProcessRun?> AskAsync(IReadOnlyList<string> arguments, CancellationToken cancellationToken)
    {
        try
        {
            return await FfmpegProcess.RunAsync(options.FfprobePath, arguments, options.ProbeTimeout, lowPriority: false, cancellationToken);
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return null;
        }
    }
}
