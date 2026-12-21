namespace SipatOnline.Learning.Application.Captions;

/// <summary>
/// Libras for the videos captioned before it was made by itself. Once each time the API starts, every video with
/// Portuguese subtitles and no Libras goes to the queue, and so does one signed word by word because the government's
/// translator was out (it keeps those signs until the new ones). Libras costs nothing, so the whole library can have it;
/// the other languages are billed by Workers AI and are still asked for in the library.
/// </summary>
public sealed class SignLanguageCatchUp(
    ICaptionQueueStore queue, ICaptionJobs jobs, CaptionCommands commands, CaptionQueueSettings settings, TimeProvider clock)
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
        foreach (var videoId in again)
        {
            await jobs.QueueTranslationAsync(videoId, signs, keepRevised: true, clock.GetUtcNow(), cancellationToken);
        }

        await jobs.SaveAsync(cancellationToken);
        return again.Count + await commands.RequestMissingTranslationsAsync(signs, cancellationToken);
    }
}
