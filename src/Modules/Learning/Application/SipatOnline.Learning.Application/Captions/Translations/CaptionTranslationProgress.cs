namespace SipatOnline.Learning.Application.Captions.Translations;

/// <summary>How far the translations to one language are.</summary>
public sealed record CaptionTranslationProgress(string Language, string Label, int Ready, int Queued, int Failed);
