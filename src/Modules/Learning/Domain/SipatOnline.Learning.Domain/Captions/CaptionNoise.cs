namespace SipatOnline.Learning.Domain.Captions;

/// <summary>
/// What the listener writes over music, where nobody speaks: a label of the background ("Música", "[Aplausos]"), or the
/// credit of a subtitle it learned from ("Legendas pela comunidade Amara.org"). A credit is the work done and whom it
/// thanks: names and little else. A sentence about a subtitle has other words, and is speech.
/// </summary>
public static class CaptionNoise
{
    public static bool Is(string text)
    {
        var words = text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Select(Bare).Where(word => word.Length > 0).ToArray();
        return words switch
        {
            [var label] when CaptionNoiseWords.Labels.Contains(label) => true,
            [var work, .. var rest] when CaptionNoiseWords.Work.Contains(work) => rest.All(IsOfACredit),
            _ => false,
        };
    }

    private static bool IsOfACredit(string word) =>
        CaptionNoiseWords.Work.Contains(word) || CaptionNoiseWords.Around.Contains(word) || IsName(word);

    /// <summary>A name, or an address: "Maria", "amara.org". "NR-35" is what the lesson is about.</summary>
    private static bool IsName(string word) =>
        !word.Any(char.IsDigit) && (char.IsUpper(word[0]) || word.Contains('.', StringComparison.Ordinal));

    /// <summary>The word without the signs around it: brackets, notes, commas.</summary>
    private static string Bare(string word)
    {
        var (first, last) = (Array.FindIndex(word.ToCharArray(), char.IsLetterOrDigit), Array.FindLastIndex(word.ToCharArray(), char.IsLetterOrDigit));
        return first < 0 ? string.Empty : word[first..(last + 1)];
    }
}
