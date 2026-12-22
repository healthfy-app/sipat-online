using System.Globalization;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Dubs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Makes the sound of a dub: every sentence of the subtitles spoken, fitted to its time and laid over the original.</summary>
public sealed class DubSoundtrack(
    IPlatformCourseVideoStorage storage,
    FfmpegVideoTranscoder transcoder,
    ISpeechSynthesizer voice,
    VideoCaptionOptions options)
{
    /// <summary>The voice that speaks for <paramref name="asked"/>.</summary>
    public string SpeakerOf(string asked) => voice.SpeakerOf(asked);

    /// <summary>Speaks, fits, mixes and stores the dub, working in <paramref name="folder"/>; the characters spoken.</summary>
    public async Task<int> MakeAsync(
        Guid videoId, string language, string vtt, string speaker, string folder, CancellationToken cancellationToken)
    {
        var rendition = DubLanguages.RenditionOf(language) ?? throw new InvalidOperationException("Não há voz para este idioma.");
        var sentences = CaptionSentences.Build(CaptionSentences.Parse(vtt));
        if (sentences.Count == 0) throw new InvalidOperationException("A legenda deste idioma está vazia.");

        Directory.CreateDirectory(folder);
        var paths = new List<string>(sentences.Count);
        var durations = new List<double>(sentences.Count);
        for (var index = 0; index < sentences.Count; index++)
        {
            var path = Path.Combine(folder, string.Create(CultureInfo.InvariantCulture, $"s-{index:000}.mp3"));
            await voice.SynthesizeAsync(sentences[index].Text, language, speaker, path, cancellationToken);
            var milliseconds = await transcoder.ProbeDurationMillisecondsAsync(path, cancellationToken)
                ?? throw new InvalidOperationException("Não foi possível ler o áudio de uma das falas.");
            paths.Add(path);
            durations.Add(milliseconds / 1000.0);
        }

        var plan = DubTiming.Plan(sentences, durations, options.DubMaximumSpeed);
        var clips = paths.Select((path, index) => new DubClip(path, plan[index].Start, plan[index].Tempo)).ToList();
        var original = await OriginalAsync(videoId, folder, cancellationToken);
        var output = Path.Combine(folder, "dub.m4a");
        var error = await transcoder.MixDubAsync(original, clips, output, options.DubOriginalVolume, cancellationToken);
        if (error is not null) throw new InvalidOperationException($"Não foi possível montar a faixa de áudio: {error}");
        await storage.SaveRenditionAsync(videoId, rendition, output, cancellationToken);
        return sentences.Sum(sentence => sentence.Text.Length);
    }

    /// <summary>ffmpeg reads only the sound of the original straight from a signed link; a local storage hands over the file.</summary>
    private async Task<string> OriginalAsync(Guid videoId, string folder, CancellationToken cancellationToken)
    {
        var link = await storage.GetPlaybackUrlAsync(videoId, VideoRendition.Hd720, TimeSpan.FromHours(1), cancellationToken);
        if (link is not null)
        {
            return link.AbsoluteUri;
        }

        await using var source = await storage.OpenReadAsync(videoId, VideoRendition.Hd720, cancellationToken)
            ?? throw new InvalidOperationException("O arquivo do vídeo não foi encontrado.");
        var original = Path.Combine(folder, "video.mp4");
        await using var copy = File.Create(original);
        await source.CopyToAsync(copy, cancellationToken);
        return original;
    }
}
