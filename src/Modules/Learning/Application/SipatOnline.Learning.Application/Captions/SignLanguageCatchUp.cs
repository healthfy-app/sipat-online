using SipatOnline.Learning.Application.Captions.Translations;
using SipatOnline.Learning.Application.Captions.Work;

namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Libras for the videos captioned before it was made by itself. Once each time the API starts, every video with
/// Portuguese subtitles and no Libras goes to the queue, and so does one signed word by word because the government's
/// translator was out (it keeps those signs until the new ones). Libras costs nothing, so the whole library can have it;
/// the other languages are billed by Workers AI and are still asked for in the library.
/// </summary>
public sealed class SignLanguageCatchUp(
    ICaptionQueueStore queue, ICaptionJobs jobs, MissingTranslations missing, CaptionQueueSettings settings, TimeProvider clock)
{
    /// <summary>How many videos went to the queue. What the operation turned off, or sent by hand, is left alone.</summary>
    public async Task<int> QueueAsync(CancellationToken cancellationToken)
    {
        var signs = CaptionLanguages.SignLanguage;
        if (!settings.Languages.Contains(signs))
        {
            return 0;
        }

        var again = await queue.SignedWordByWordAsync(cancellationToken);
        await jobs.QueueTranslationsAsync(again, signs, clock.GetUtcNow(), cancellationToken);
        await jobs.SaveAsync(cancellationToken);
        return again.Count + await missing.QueueAsync(signs, cancellationToken);
    }
}
