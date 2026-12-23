using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Captions;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Captions;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>
/// Makes the dub the queue picked: every sentence of the subtitles spoken, fitted to its time and laid over the original.
/// What becomes of the outcome is <see cref="DubResults"/>'s.
/// </summary>
public sealed class DubMaking(IDubStudio studio, DubResults results, DubSettings settings, QueueTry tries, IDubLog log)
{
    public Task MakeAsync(CaptionJob job, CancellationToken cancellationToken)
    {
        var (videoId, language) = job;
        return tries.RunAsync(
            videoId,
            QueuedWork.Dubbing(language),
            async () =>
            {
                var speaker = studio.SpeakerOf(await results.VoiceAsync(videoId, language, cancellationToken));
                var characters = await SpeakAsync(videoId, language, speaker, cancellationToken);
                await results.RecordAsync(videoId, language, DubStatus.Ready, null, characters, speaker, cancellationToken);
                log.Dubbed(videoId, language, characters);
            },
            async exception =>
            {
                log.NotDubbed(videoId, language, exception);
                await results.RecordAsync(videoId, language, DubStatus.Failed, exception.Message, null, null, CancellationToken.None);
            },
            cancellationToken);
    }

    /// <summary>The whole dub, spoken and kept; how many characters were spoken, which is what the voice is billed by.</summary>
    private async Task<int> SpeakAsync(Guid videoId, string language, string speaker, CancellationToken cancellationToken)
    {
        var subtitles = await results.SubtitlesAsync(videoId, language, cancellationToken)
            ?? throw new InvalidOperationException("O vídeo não tem legenda neste idioma para dublar.");
        var rendition = DubLanguages.RenditionOf(language) ?? throw new InvalidOperationException("Não há voz para este idioma.");
        var sentences = CaptionSentences.Join(WebVtt.Read(subtitles));
        if (sentences.Count == 0) throw new InvalidOperationException("A legenda deste idioma está vazia.");

        using var recording = studio.Record(videoId);
        var durations = new List<double>(sentences.Count);
        foreach (var sentence in sentences)
            durations.Add(await recording.SpeakAsync(sentence.Text, language, speaker, cancellationToken));

        await recording.KeepAsync(DubTiming.Plan(sentences, durations, settings.MaximumSpeed), rendition, cancellationToken);
        return sentences.Sum(sentence => sentence.Text.Length);
    }
}
