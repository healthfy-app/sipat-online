using System.Globalization;
using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;
using SipatOnline.Learning.Application.Videos;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Makes the sound of a dub: each sentence an mp3 of the voice engine, laid over the original with ffmpeg and stored beside the video.</summary>
public sealed class DubStudio(
    ISpeechSynthesizer voice,
    FfmpegVideoTranscoder transcoder,
    VideoSound sound,
    IPlatformCourseVideoStorage storage,
    VideoCaptionOptions options,
    VideoConversionOptions conversion) : IDubStudio
{
    public string SpeakerOf(string asked) => voice.SpeakerOf(asked);

    public IDubRecording Record(Guid videoId) =>
        new Recording(this, videoId, WorkFolder.Create(ConversionWorkspace.DubFolder(conversion, videoId)));

    /// <summary>The sentence spoken into <paramref name="path"/>; how many seconds it takes.</summary>
    private async Task<double> SpeakAsync(string text, string language, string speaker, string path, CancellationToken cancellationToken)
    {
        await voice.SynthesizeAsync(text, language, speaker, path, cancellationToken);
        var milliseconds = await transcoder.ProbeDurationMillisecondsAsync(path, cancellationToken)
            ?? throw new InvalidOperationException("Não foi possível ler o áudio de uma das falas.");
        return milliseconds / 1000.0;
    }

    private async Task MixAsync(Guid videoId, IReadOnlyList<DubClip> clips, VideoRendition rendition, string folder, CancellationToken cancellationToken)
    {
        var original = await sound.InputAsync(videoId, folder, cancellationToken);
        var output = Path.Combine(folder, "dub.m4a");
        var error = await transcoder.MixDubAsync(original, clips, output, options.DubOriginalVolume, cancellationToken);
        if (error is not null) throw new InvalidOperationException($"Não foi possível montar a faixa de áudio: {error}");

        await storage.SaveRenditionAsync(videoId, rendition, output, cancellationToken);
    }

    private sealed class Recording(DubStudio studio, Guid videoId, WorkFolder folder) : IDubRecording
    {
        private readonly List<string> spoken = [];

        public Task<double> SpeakAsync(string text, string language, string speaker, CancellationToken cancellationToken)
        {
            var path = Path.Combine(folder.Path, string.Create(CultureInfo.InvariantCulture, $"s-{spoken.Count:000}.mp3"));
            spoken.Add(path);
            return studio.SpeakAsync(text, language, speaker, path, cancellationToken);
        }

        public Task KeepAsync(IReadOnlyList<DubPlace> places, VideoRendition rendition, CancellationToken cancellationToken) =>
            studio.MixAsync(
                videoId, spoken.Select((path, index) => new DubClip(path, places[index].Start, places[index].Tempo)).ToList(),
                rendition, folder.Path, cancellationToken);

        public void Dispose() => folder.Dispose();
    }
}
