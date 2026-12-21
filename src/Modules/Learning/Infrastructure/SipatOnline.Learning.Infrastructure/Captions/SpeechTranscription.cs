using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The speech of a video as WebVTT: its sound from the stored 720p (ffmpeg), Whisper on each piece, then the cues.</summary>
public sealed class SpeechTranscription(
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    WorkersAiSpeechClient speech,
    VideoCaptionOptions options,
    VideoConversionOptions conversion)
{
    /// <summary>The WebVTT of the video's speech, or null when nobody speaks in it. The work folder goes away after.</summary>
    public async Task<string?> TranscribeAsync(Guid videoId, CancellationToken cancellationToken)
    {
        var folder = Path.Combine(WorkFolder(), videoId.ToString("N"));
        try
        {
            return await TranscribeAsync(videoId, folder, cancellationToken);
        }
        finally
        {
            try
            {
                if (Directory.Exists(folder)) Directory.Delete(folder, recursive: true);
            }
            catch (IOException)
            {
            }
        }
    }

    private async Task<string?> TranscribeAsync(Guid videoId, string folder, CancellationToken cancellationToken)
    {
        Directory.CreateDirectory(folder);
        // ffmpeg reads only the sound straight from a signed link; a local storage hands over the file instead
        var link = await storage.GetPlaybackUrlAsync(videoId, VideoRendition.Hd720, TimeSpan.FromHours(1), cancellationToken);
        string input;
        if (link is not null)
        {
            input = link.AbsoluteUri;
        }
        else
        {
            await using var source = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, cancellationToken)
                ?? throw new InvalidOperationException("O arquivo do vídeo não foi encontrado.");
            input = Path.Combine(folder, "video.mp4");
            await using var copy = File.Create(input);
            await source.CopyToAsync(copy, cancellationToken);
        }

        var pieces = await transcoder.ExtractSpeechAudioAsync(input, Path.Combine(folder, "audio"), options.PieceLength, cancellationToken);
        if (pieces.Count == 0)
        {
            throw new InvalidOperationException("Não foi possível ler o áudio do vídeo.");
        }

        var transcribed = new List<IReadOnlyList<SpeechSegment>>(pieces.Count);
        foreach (var piece in pieces)
        {
            transcribed.Add(await speech.TranscribeAsync(piece, cancellationToken));
        }

        var cues = CaptionCues.Build(transcribed, options.PieceLength.TotalSeconds);
        return cues.Count == 0 ? null : CaptionCues.ToVtt(cues);
    }

    private string WorkFolder() =>
        Path.Combine(string.IsNullOrWhiteSpace(conversion.WorkPath) ? Path.GetTempPath() : conversion.WorkPath, "captions");
}
