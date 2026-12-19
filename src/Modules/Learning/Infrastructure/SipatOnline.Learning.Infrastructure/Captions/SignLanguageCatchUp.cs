using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>
/// Libras for the videos captioned before it was made by itself. Once each time the API starts, every video with
/// Portuguese subtitles and no Libras goes to the queue, and so does one signed word by word because the government's
/// translator was out (it keeps those signs until the new ones). Libras costs nothing, so the whole library can have it;
/// the other languages are billed by Workers AI and are still asked for in the library.
/// </summary>
public sealed class SignLanguageCatchUp(
    PlatformDbContext db, VideoCaptionProcessor processor, VideoCaptionOptions options, TimeProvider clock)
{
    /// <summary>How many videos went to the queue. What the operation turned off, or sent by hand, is left alone.</summary>
    public async Task<int> QueueAsync(CancellationToken cancellationToken)
    {
        var signs = PlatformVideoCaptionEntity.SignLanguage;
        if (!options.Languages.Contains(signs))
        {
            return 0;
        }

        var portuguese = PlatformVideoCaptionEntity.Portuguese;
        var ready = PlatformVideoCaptionEntity.Ready;
        var queued = PlatformVideoCaptionEntity.Queued;
        var wordByWord = VLibrasGlossTranslator.WordByWord;
        var now = clock.GetUtcNow();
        var again = await db.PlatformVideoCaptions
            .Where(caption => caption.Language == signs && caption.Status == ready && caption.Engine == wordByWord && !caption.Revised)
            .Where(caption => db.PlatformVideoCaptions.Any(source =>
                source.VideoId == caption.VideoId && source.Language == portuguese && source.Status == ready && source.Vtt != null))
            .ExecuteUpdateAsync(
                row => row.SetProperty(caption => caption.Status, queued)
                    .SetProperty(caption => caption.Attempts, 0)
                    .SetProperty(caption => caption.UpdatedAt, now),
                cancellationToken);
        return again + await processor.RequestMissingTranslationsAsync(signs, cancellationToken);
    }
}
