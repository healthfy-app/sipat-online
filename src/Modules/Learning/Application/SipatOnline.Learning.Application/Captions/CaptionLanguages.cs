namespace SipatOnline.Learning.Application.Captions;

/// <summary>The languages of the subtitles: Portuguese, made from the speech, and the ones translated from it.</summary>
public static class CaptionLanguages
{
    public const string Portuguese = "pt-BR";

    /// <summary>
    /// Libras, kept like one more language of the subtitles: the same sentences in the same times, each written as the
    /// signs the avatar makes (the gloss). The player never shows it as text.
    /// </summary>
    public const string SignLanguage = "libras";

    /// <summary>The languages a video can be translated to.</summary>
    public static bool IsTranslation(string language) => language is "es" or "en" or SignLanguage;
}
