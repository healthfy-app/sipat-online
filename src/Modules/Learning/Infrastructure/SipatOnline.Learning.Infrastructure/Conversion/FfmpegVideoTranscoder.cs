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

/// <summary>Converts a video to one of the library formats with ffmpeg, at low CPU priority.</summary>
public sealed class FfmpegVideoTranscoder(VideoConversionOptions options)
{
    public static IReadOnlyList<string> ArgumentsFor(string inputPath, string outputPath, VideoRendition rendition)
    {
        // Quality with a ceiling: a calm scene takes only the bits it needs, and a busy one is not starved by an average.
        var (height, profile, quality, maxRate, bufferSize, audioBitrate) = rendition switch
        {
            VideoRendition.Sd480 => (480, "main", "25", "1M", "2M", "96k"),
            VideoRendition.Fhd1080 => (1080, "high", "23", "5M", "8M", "128k"),
            _ => (720, "high", "23", "2500k", "4M", "128k")
        };

        return
        [
            "-hide_banner", "-nostdin", "-y",
            "-i", inputPath,
            "-vf", $"scale=-2:'min({height},trunc(ih/2)*2)'",
            "-c:v", "libx264", "-profile:v", profile, "-pix_fmt", "yuv420p", "-preset", "veryfast",
            "-crf", quality, "-maxrate", maxRate, "-bufsize", bufferSize,
            "-c:a", "aac", "-b:a", audioBitrate,
            "-movflags", "+faststart",
            outputPath
        ];
    }

    public async Task<TranscodeResult> TranscodeAsync(
        string inputPath, string outputPath, VideoRendition rendition, CancellationToken cancellationToken)
    {
        try
        {
            var run = await FfmpegProcess.RunAsync(
                options.FfmpegPath, ArgumentsFor(inputPath, outputPath, rendition), options.Timeout, lowPriority: true, cancellationToken);
            if (run.TimedOut) return new TranscodeResult(false, "A conversão excedeu o tempo limite.");
            if (run.Canceled) return new TranscodeResult(false, "A conversão foi cancelada.", Canceled: true);

            return run.ExitCode == 0
                ? new TranscodeResult(true, null)
                : new TranscodeResult(false, ProcessRun.Tail(run.Error, $"ffmpeg terminou com o código {run.ExitCode}."));
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return new TranscodeResult(false, ProcessRun.Tail(exception.Message, "Falha ao executar o ffmpeg."));
        }
    }

    /// <summary>
    /// Writes the frame a second into the video as a small JPEG, the picture its card shows. False when there is
    /// none to take (a video shorter than a second, a failure of ffmpeg): the card then shows the video itself.
    /// </summary>
    public async Task<bool> ExtractPosterAsync(string inputPath, string outputPath, CancellationToken cancellationToken)
    {
        try
        {
            var run = await FfmpegProcess.RunAsync(
                options.FfmpegPath,
                [
                    "-hide_banner", "-nostdin", "-y",
                    "-ss", "1", "-i", inputPath,
                    "-frames:v", "1", "-update", "1",
                    "-vf", "scale=640:-2",
                    "-q:v", "4",
                    outputPath
                ],
                options.ProbeTimeout,
                lowPriority: true,
                cancellationToken);
            return run.ExitCode == 0 && File.Exists(outputPath) && new FileInfo(outputPath).Length > 0;
        }
        catch (Exception exception) when (exception is not OutOfMemoryException)
        {
            return false;
        }
    }
}
