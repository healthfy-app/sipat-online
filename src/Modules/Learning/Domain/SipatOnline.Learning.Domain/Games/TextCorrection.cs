using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>Tells a text that was corrected from another text written in its place.</summary>
internal static partial class TextCorrection
{
    /// <summary>In a word shorter than this no letter is a slip: "Sim" and "Fim" are two answers.</summary>
    private const int ShortestCorrected = 4;

    /// <summary>
    /// Whether it is the text of before with another accent, capital, space or sign, or with one slip corrected in some of its
    /// words. A number is never a slip: "2 metros" and "3 metros" are two answers.
    /// </summary>
    public static bool IsOf(string before, string now)
    {
        if (before == now) return true;
        var (old, current) = (Words(before), Words(now));
        if (old.Length == 0 || !Numbers(old).SequenceEqual(Numbers(current))) return false;
        return string.Concat(old) == string.Concat(current) ||
            (old.Length == current.Length && old.Zip(current).All(word => word.First == word.Second || IsSlip(word.First, word.Second)));
    }

    /// <summary>One letter changed, put in, left out or swapped with the next one; the first letter is what most tells two words apart.</summary>
    private static bool IsSlip(string before, string now)
    {
        var shortest = Math.Min(before.Length, now.Length);
        if (shortest < ShortestCorrected || before[0] != now[0]) return false;
        var start = 1;
        while (start < shortest && before[start] == now[start]) start++;
        var end = 0;
        while (end < shortest - start && before[^(end + 1)] == now[^(end + 1)]) end++;
        var (gone, came) = (before[start..^end], now[start..^end]);
        return (gone.Length <= 1 && came.Length <= 1) || (gone.Length == 2 && came.Length == 2 && gone[0] == came[1] && gone[1] == came[0]);
    }

    private static IEnumerable<string> Numbers(IEnumerable<string> words) => words.Where(word => char.IsDigit(word[0]));

    /// <summary>Its words and its numbers, in small letters and without accents.</summary>
    private static string[] Words(string text) => [.. Word().Matches(string.Concat(text.Normalize(NormalizationForm.FormD)
        .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
        .Select(char.ToLowerInvariant))).Select(match => match.Value)];

    [GeneratedRegex(@"\p{L}+|\p{Nd}+")]
    private static partial Regex Word();
}
