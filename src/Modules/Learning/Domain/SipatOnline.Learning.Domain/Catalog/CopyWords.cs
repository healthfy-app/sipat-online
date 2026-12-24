using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>How the copy of something is named.</summary>
public static class CopyWords
{
    private const string Suffix = " (cópia)";

    /// <summary>The name of a copy: the source's, cut so that saying it is a copy still fits in <paramref name="maximumLength"/> letters.</summary>
    public static string NameOf(string source, int maximumLength) => source.UpTo(maximumLength - Suffix.Length) + Suffix;
}
