using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Infrastructure.Captions;

/// <summary>Who translates the subtitles to a language: the government's translator for Libras, the model for the rest.</summary>
public sealed class CaptionTranslators(ITextTranslator translator, VLibrasGlossTranslator signs) : ICaptionTranslators
{
    public ITextTranslator For(string language) => language == CaptionLanguages.SignLanguage ? signs : translator;
}
