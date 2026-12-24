using System.Globalization;

namespace SipatOnline.BuildingBlocks.Domain;

/// <summary>Brazilian Portuguese, whatever culture the server runs with: how numbers and dates are written, and how names are put in order and looked for.</summary>
public static class Portuguese
{
    public static CultureInfo Culture { get; } = CultureInfo.GetCultureInfo("pt-BR");

    /// <summary>The order of a list of names: a capital letter or an accent sends nobody to the end of it.</summary>
    public static StringComparer ByName { get; } = StringComparer.Create(Culture, ignoreCase: true);

    /// <summary>The same word, with or without capital letters and accents.</summary>
    public static StringComparer SameWord { get; } = StringComparer.Create(Culture, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace);

    /// <summary>The letters that are one and the same for whoever searches: each line is a letter and the ones with its accents.</summary>
    public static IReadOnlyList<string> SameLetters { get; } = ["aáàâãä", "cç", "eéèêë", "iíìîï", "nñ", "oóòôõö", "uúùûü"];

    /// <summary>Whether <paramref name="search"/> is somewhere in <paramref name="text"/>, with or without capital letters and accents, as the lists of the screens look for a name.</summary>
    public static bool Finds(string text, string search) =>
        Culture.CompareInfo.IndexOf(text, search, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) >= 0;
}
