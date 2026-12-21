using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Learning.Application.Dubs;

/// <summary>The languages a video can be dubbed in, each with the stored file of its sound.</summary>
public static class DubLanguages
{
    /// <summary>The stored file of a dub; null for a language with none.</summary>
    public static VideoRendition? RenditionOf(string language) => language == "es" ? VideoRendition.DubEs : null;
}
