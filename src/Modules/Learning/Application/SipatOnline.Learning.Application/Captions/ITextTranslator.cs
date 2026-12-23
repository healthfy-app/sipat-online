namespace SipatOnline.Learning.Application.Captions;

/// <summary>Who translates the sentences. One engine for each kind of language; another plugs in here.</summary>
public interface ITextTranslator
{
    /// <summary>Stored with each translation, so it is known what made it.</summary>
    string Engine { get; }

    /// <summary>The same sentences, in the same order, in <paramref name="language"/>.</summary>
    Task<IReadOnlyList<string>> TranslateAsync(IReadOnlyList<string> sentences, string language, CancellationToken cancellationToken);
}
