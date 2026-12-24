using SipatOnline.Learning.Application.Captions.Translations;

namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>
/// Makes what the queue picked: the Portuguese subtitles of one video from its speech, or their translation to another
/// language. What becomes of the outcome is <see cref="CaptionResults"/>'s.
/// </summary>
public sealed class CaptionMaking(IVideoSpeech speech, ICaptionTranslators translators, CaptionResults results, QueueTry tries, ICaptionLog log)
{
    public async Task MakeAsync(CaptionJob job, CancellationToken cancellationToken)
    {
        var since = await results.ChangedAtAsync(job, cancellationToken);
        await (job.Language == CaptionLanguages.Portuguese
            ? CaptionAsync(job, since, cancellationToken)
            : TranslateAsync(job, since, cancellationToken));
    }

    /// <summary>
    /// The Portuguese subtitles of one video. Of one deleted, or whose subtitles a person changed, while it was listened to
    /// there is nothing to say.
    /// </summary>
    private Task CaptionAsync(CaptionJob job, DateTimeOffset since, CancellationToken cancellationToken) =>
        tries.RunAsync(
            job.VideoId,
            job.Language,
            async () =>
            {
                var cues = CaptionCues.FromSpeech(await speech.ListenAsync(job.VideoId, cancellationToken));
                var spoken = cues.Count > 0;
                var made = spoken ? CaptionOutcome.Made(WebVtt.Write(cues)) : CaptionOutcome.NoSpeech;
                if (await results.RecordAsync(job, since, made, cancellationToken)) log.Captioned(job.VideoId, spoken);
            },
            async exception =>
            {
                log.NotCaptioned(job.VideoId, exception);
                var failed = CaptionOutcome.Failed(WorkFailedException.Told(exception, CaptionWorkErrors.NotCaptioned));
                await results.RecordAsync(job, since, failed, CancellationToken.None);
            },
            cancellationToken);

    /// <summary>The subtitles of one video in another language, from its Portuguese ones.</summary>
    private Task TranslateAsync(CaptionJob job, DateTimeOffset since, CancellationToken cancellationToken) =>
        tries.RunAsync(
            job.VideoId,
            job.Language,
            async () =>
            {
                var source = await results.PortugueseSourceAsync(job.VideoId, cancellationToken)
                    ?? throw new WorkFailedException(CaptionWorkErrors.NothingToTranslate);
                var sentences = CaptionSentences.Join(WebVtt.Read(source));
                if (sentences.Count == 0) throw new WorkFailedException(CaptionWorkErrors.PortugueseEmpty);

                var translated = await translators.For(job.Language)
                    .TranslateAsync(sentences.Select(sentence => sentence.Text).ToList(), job.Language, cancellationToken);
                var made = CaptionOutcome.Made(WebVtt.Write(CaptionSentences.Translated(sentences, translated.Sentences)), translated.Engine);
                if (await results.RecordAsync(job, since, made, cancellationToken)) log.Translated(job.VideoId, job.Language);
            },
            async exception =>
            {
                log.NotTranslated(job.VideoId, job.Language, exception);
                var failed = CaptionOutcome.Failed(WorkFailedException.Told(exception, CaptionWorkErrors.NotTranslated));
                await results.RecordAsync(job, since, failed, CancellationToken.None);
            },
            cancellationToken);
}
