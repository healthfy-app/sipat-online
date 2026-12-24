using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Dubs;

/// <summary>Makes the sound of a dub: the sentences spoken, laid over the original with ffmpeg and stored beside the video.</summary>
public sealed class DubStudio(
    ISpeechSynthesizer voice,
    SpokenSentences sentences,
    FfmpegSound ffmpeg,
    VideoSound sound,
    VideoDubOptions options,
    VideoConversionOptions conversion) : IDubStudio
{
    public string SpeakerOf(DubRole role) => voice.SpeakerOf(role);

    public IDubRecording Record(Guid videoId)
    {
        sentences.ForgetOld();
        return new Recording(this, sentences, videoId);
    }

    private async Task MixAsync(Guid videoId, IReadOnlyList<DubClip> clips, VideoRendition rendition, CancellationToken cancellationToken)
    {
        using var folder = WorkFolder.Create(Path.Combine(ConversionWorkspace.DubFolder(conversion, videoId), "mix"));
        var original = await sound.InputAsync(videoId, folder.Path, cancellationToken);
        var output = Path.Combine(folder.Path, "dub.m4a");
        await ffmpeg.MixDubAsync(original, clips, output, options.OriginalVolume, cancellationToken);
        await sound.KeepAsync(videoId, rendition, output, cancellationToken);
    }

    private sealed class Recording(DubStudio studio, SpokenSentences sentences, Guid videoId) : IDubRecording
    {
        private readonly List<string> spoken = [];

        public async Task<double> SpeakAsync(string text, string language, string speaker, CancellationToken cancellationToken)
        {
            var sentence = await sentences.SpeakAsync(videoId, text, language, speaker, cancellationToken);
            spoken.Add(sentence.Path);
            return sentence.Seconds;
        }

        public Task KeepAsync(IReadOnlyList<DubPlace> places, VideoRendition rendition, CancellationToken cancellationToken) =>
            studio.MixAsync(
                videoId, spoken.Select((path, index) => new DubClip(path, places[index].Start, places[index].Tempo)).ToList(), rendition, cancellationToken);
    }
}
