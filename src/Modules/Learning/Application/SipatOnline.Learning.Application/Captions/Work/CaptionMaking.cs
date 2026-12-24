using SipatOnline.Learning.Application.Captions.Translations;

namespace SipatOnline.Learning.Application.Captions.Work;

/// <summary>
/// Makes what the queue picked: the Portuguese subtitles of one video from its speech, or their translation to another
/// language. What becomes of the outcome is <see cref="CaptionResults"/>'s.
/// </summary>
public sealed class CaptionMaking(IVideoSpeech speech, ICaptionTranslators translators, CaptionResults results, QueueTry tries, ICaptionLog log)
{
    public Task MakeAsync(CaptionJob job, CancellationToken cancellationToken) =>
        job.Language == CaptionLanguages.Portuguese
            ? CaptionAsync(job.VideoId, cancellationToken)
            : TranslateAsync(job.VideoId, job.Language, cancellationToken);

    /// <summary>
    /// The Portuguese subtitles of one video; new ones send their translations back to the queue. Of a video deleted while it
    /// was listened to nothing is left to do or to say.
    /// </summary>
    private Task CaptionAsync(Guid videoId, CancellationToken cancellationToken) =>
        tries.RunAsync(
            videoId,
            CaptionLanguages.Portuguese,
            async () =>
            {
                var cues = CaptionCues.FromSpeech(await speech.ListenAsync(videoId, cancellationToken));
                var spoken = cues.Count > 0;
                var kept = await results.RecordAsync(
                    videoId, spoken ? CaptionStatus.Ready : CaptionStatus.Empty, spoken ? WebVtt.Write(cues) : null, null, cancellationToken);
                if (!kept) return;
                if (spoken) await results.QueueTranslationsAsync(videoId, cancellationToken);
                log.Captioned(videoId, spoken);
            },
            async exception =>
            {
                log.NotCaptioned(videoId, exception);
                await results.RecordAsync(videoId, CaptionStatus.Failed, null, WorkFailedException.Told(exception, CaptionWorkErrors.NotCaptioned), CancellationToken.None);
            },
            cancellationToken);

    /// <summary>The subtitles of one video in another language, from its Portuguese ones.</summary>
    private Task TranslateAsync(Guid videoId, string language, CancellationToken cancellationToken) =>
        tries.RunAsync(
            videoId,
            language,
            async () =>
            {
                var source = await results.PortugueseSourceAsync(videoId, cancellationToken)
                    ?? throw new WorkFailedException(CaptionWorkErrors.NothingToTranslate);
                var sentences = CaptionSentences.Join(WebVtt.Read(source));
                if (sentences.Count == 0) throw new WorkFailedException(CaptionWorkErrors.PortugueseEmpty);

                var translated = await translators.For(language)
                    .TranslateAsync(sentences.Select(sentence => sentence.Text).ToList(), language, cancellationToken);
                var kept = await results.RecordAsync(
                    videoId, CaptionStatus.Ready, WebVtt.Write(CaptionSentences.Translated(sentences, translated.Sentences)), null,
                    cancellationToken, language, translated.Engine);
                if (kept) log.Translated(videoId, language);
            },
            async exception =>
            {
                log.NotTranslated(videoId, language, exception);
                await results.RecordAsync(
                    videoId, CaptionStatus.Failed, null, WorkFailedException.Told(exception, CaptionWorkErrors.NotTranslated), CancellationToken.None, language);
            },
            cancellationToken);
}
