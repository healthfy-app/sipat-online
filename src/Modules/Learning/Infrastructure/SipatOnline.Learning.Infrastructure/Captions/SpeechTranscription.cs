using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Hears a video: its sound from the stored 720p (ffmpeg), cut into pieces, and Whisper on each of them.</summary>
public sealed class SpeechTranscription(
    VideoSound sound,
    FfmpegVideoTranscoder transcoder,
    WorkersAiSpeechClient speech,
    VideoCaptionOptions options,
    VideoConversionOptions conversion) : IVideoSpeech
{
    public async Task<HeardSpeech> ListenAsync(Guid videoId, CancellationToken cancellationToken)
    {
        using var folder = WorkFolder.Create(ConversionWorkspace.CaptionFolder(conversion, videoId));
        var input = await sound.InputAsync(videoId, folder.Path, cancellationToken);
        var pieces = await transcoder.ExtractSpeechAudioAsync(input, Path.Combine(folder.Path, "audio"), options.PieceLength, cancellationToken);
        if (pieces.Count == 0) throw new InvalidOperationException("Não foi possível ler o áudio do vídeo.");

        var heard = new List<IReadOnlyList<SpeechSegment>>(pieces.Count);
        foreach (var piece in pieces) heard.Add(await speech.TranscribeAsync(piece, cancellationToken));
        return new HeardSpeech(heard, options.PieceLength.TotalSeconds);
    }
}
