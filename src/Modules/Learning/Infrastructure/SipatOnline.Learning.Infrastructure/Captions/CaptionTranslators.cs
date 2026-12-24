using SipatOnline.Learning.Application.Captions.Translations;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Who translates the subtitles to a language: the government's translator for Libras, the model for the rest.</summary>
public sealed class CaptionTranslators(ITextTranslator translator, VLibrasGlossTranslator signs) : ICaptionTranslators
{
    public ITextTranslator For(string language) => language == CaptionLanguages.SignLanguage ? signs : translator;
}
