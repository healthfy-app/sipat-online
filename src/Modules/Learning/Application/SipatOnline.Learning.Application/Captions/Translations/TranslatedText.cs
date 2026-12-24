namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>What a translator gave: the sentences, in the order they were asked, and what made them (stored with the translation).</summary>
public sealed record TranslatedText(IReadOnlyList<string> Sentences, string Engine);
