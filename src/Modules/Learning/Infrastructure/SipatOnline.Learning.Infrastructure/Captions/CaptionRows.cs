namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>The conditions of the subtitles' queue, the same for whoever picks the next one and whoever counts them.</summary>
internal static class CaptionRows
{
    /// <summary>The Portuguese ones that are ready: the only ones a translation and the signs are made from (<see cref="VideoCaption.FeedsTranslations"/>).</summary>
    public static IQueryable<PlatformVideoCaptionEntity> ReadyPortuguese(this IQueryable<PlatformVideoCaptionEntity> captions) =>
        captions.Where(caption => caption.Language == CaptionLanguages.Portuguese && caption.Status == CaptionStatus.Ready && caption.Vtt != null);

    /// <summary>The ones that failed some time ago and still have tries left.</summary>
    public static IQueryable<PlatformVideoCaptionEntity> ToTryAgain(
        this IQueryable<PlatformVideoCaptionEntity> captions, DateTimeOffset retryBefore, int maximumAttempts) =>
        captions.Where(caption => caption.Status == CaptionStatus.Failed && caption.Attempts < maximumAttempts && caption.UpdatedAt < retryBefore);
}
