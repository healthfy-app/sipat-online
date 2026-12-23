using System.Globalization;
using SipatOnline.Learning.Application;

namespace SipatOnline.Learning.Infrastructure.Conversion;

/// <summary>The sound of a video with ffmpeg: cut into pieces to be written down, and mixed with a dub.</summary>
public sealed class FfmpegSound(VideoConversionOptions options, FfmpegProbe probe)
{
    /// <summary>
    /// The speech of a video as small mono mp3 pieces of <paramref name="pieceLength"/> each, in order, for the
    /// transcription (a light job: no picture is decoded). <paramref name="input"/> may be a file or a signed link.
    /// Empty when the video has no sound; a video whose sound could not be read is a failure, not a silent video.
    /// </summary>
    public async Task<IReadOnlyList<string>> ExtractSpeechAudioAsync(
        string input, string folder, TimeSpan pieceLength, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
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
        if (run.ExitCode == 0) return Directory.GetFiles(folder, "speech-*.mp3").Order(StringComparer.Ordinal).ToList();

        // stopped by a shutdown: not the video's fault, it stays in the queue
        cancellationToken.ThrowIfCancellationRequested();
        if (!run.TimedOut && await probe.HasSoundAsync(input, cancellationToken) == false) return [];

        throw Failed("Não foi possível ler o áudio do vídeo.", run);
    }

    /// <summary>
    /// The dubbed sound of a video: the original (a file or a signed link) turned down, with every spoken clip laid
    /// on it at its time, as one AAC file ready to stream.
    /// </summary>
    public async Task MixDubAsync(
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
        if (run.ExitCode == 0 && File.Exists(output)) return;

        cancellationToken.ThrowIfCancellationRequested();
        throw Failed("Não foi possível montar a faixa de áudio.", run);
    }

    /// <summary>The failure in words for the panel, with what ffmpeg said as its cause, for the log.</summary>
    private static WorkFailedException Failed(string message, ProcessRun run) =>
        new(message, new InvalidOperationException(ProcessRun.Tail(run.Error, run.TimedOut ? "ffmpeg took too long." : $"ffmpeg exited with code {run.ExitCode}.")));
}
