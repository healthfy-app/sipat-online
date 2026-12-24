namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>Who translates the sentences. One engine for each kind of language; another plugs in here.</summary>
public interface ITextTranslator
{
    /// <summary>The same sentences, in the same order, in <paramref name="language"/>, and what made them.</summary>
    Task<TranslatedText> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken);
}
