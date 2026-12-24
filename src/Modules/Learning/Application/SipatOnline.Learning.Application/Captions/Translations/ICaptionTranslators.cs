namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>The translators there are.</summary>
public interface ICaptionTranslators
{
    /// <summary>Who translates to <paramref name="language"/>.</summary>
    ITextTranslator For(string language);
}
