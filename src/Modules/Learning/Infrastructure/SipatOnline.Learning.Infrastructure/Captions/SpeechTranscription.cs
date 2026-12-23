using SipatOnline.Learning.Domain.Captions;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Hears a video: its sound from the stored 720p (ffmpeg), cut into pieces, and Whisper on each of them.</summary>
public sealed class SpeechTranscription(
    VideoSound sound,
    FfmpegSound ffmpeg,
    WorkersAiSpeechClient speech,
    VideoCaptionOptions options,
    VideoConversionOptions conversion) : IVideoSpeech
{
    public async Task<HeardSpeech> ListenAsync(Guid videoId, CancellationToken cancellationToken)
    {
        using var folder = WorkFolder.Create(ConversionWorkspace.CaptionFolder(conversion, videoId));
        var input = await sound.InputAsync(videoId, folder.Path, cancellationToken);
        var pieces = await ffmpeg.ExtractSpeechAudioAsync(input, Path.Combine(folder.Path, "audio"), options.PieceLength, cancellationToken);
        if (pieces.Count == 0) throw new InvalidOperationException("Não foi possível ler o áudio do vídeo.");

        var heard = new List<IReadOnlyList<SpeechSegment>>(pieces.Count);
        foreach (var piece in pieces) heard.Add(await speech.TranscribeAsync(piece, cancellationToken));
        return new HeardSpeech(heard, options.PieceLength.TotalSeconds);
    }
}
