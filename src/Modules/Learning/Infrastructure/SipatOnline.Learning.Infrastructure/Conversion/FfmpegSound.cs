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
using SipatOnline.Learning.Infrastructure.Captions;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The sound of a video with ffmpeg: cut into pieces to be written down, and mixed with a dub.</summary>
public sealed class FfmpegSound(VideoConversionOptions options)
{
    /// <summary>
    /// The speech of a video as small mono mp3 pieces of <paramref name="pieceLength"/> each, in order, for the
    /// transcription (a light job: no picture is decoded). <paramref name="input"/> may be a file or a signed link.
    /// Empty when the video has no sound or ffmpeg failed.
    /// </summary>
    public async Task<IReadOnlyList<string>> ExtractSpeechAudioAsync(
        string input, string folder, TimeSpan pieceLength, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        try
        {
            var run = await FfmpegProcess.RunAsync(
                options.FfmpegPath,
                [
                    "-hide_banner", "-nostdin", "-y",
                    "-i", input,
                    "-vn", "-ac", "1", "-ar", "16000", "-c:a", "libmp3lame", "-b:a", "32k",
                    "-f", "segment", "-segment_time", ((int)pieceLength.TotalSeconds).ToString(CultureInfo.InvariantCulture),
                    "-reset_timestamps", "1",
                    Path.Combine(folder, "speech-%03d.mp3")
                ],
                options.SoundTimeout,
                lowPriority: true,
                cancellationToken);
            return run.ExitCode == 0 ? Directory.GetFiles(folder, "speech-*.mp3").Order(StringComparer.Ordinal).ToList() : [];
        }
        catch (Exception exception) when (exception is not OutOfMemoryException and not OperationCanceledException)
        {
            return [];
        }
    }

    /// <summary>
    /// The dubbed sound of a video: the original (a file or a signed link) turned down, with every spoken clip laid
    /// on it at its time, as one AAC file ready to stream. Null when it worked; otherwise why it did not.
    /// </summary>
    public async Task<string?> MixDubAsync(
        string original, IReadOnlyList<DubClip> clips, string output, double originalVolume, CancellationToken cancellationToken)
    {
        var arguments = new List<string> { "-hide_banner", "-nostdin", "-y", "-i", original };
        foreach (var clip in clips) arguments.AddRange(["-i", clip.Path]);
        arguments.AddRange(
        [
            "-filter_complex", DubFilter.For(clips, originalVolume),
            "-map", "[out]", "-vn", "-c:a", "aac", "-b:a", "96k", "-movflags", "+faststart", output
        ]);
        var run = await FfmpegProcess.RunAsync(options.FfmpegPath, arguments, options.SoundTimeout, lowPriority: true, cancellationToken);
        return run.ExitCode == 0 && File.Exists(output) ? null : ProcessRun.Tail(run.Error, run.TimedOut ? "demorou demais" : "o ffmpeg falhou");
    }
}
