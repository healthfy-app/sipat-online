namespace SipatOnline.Learning.Domain.Games;

/// <summary>A sentence of "Complete a frase": the word that is missing is written between brackets, in its place.</summary>
public static class GapSentence
{
    /// <summary>The word that is missing; none when there is not exactly one, or when it is the whole sentence.</summary>
    public static string? MissingWord(string sentence)
    {
        var (start, end) = (sentence.IndexOf('['), sentence.IndexOf(']'));
        if (start < 0 || end < start || sentence.LastIndexOf('[') != start || sentence.LastIndexOf(']') != end) return null;
        var word = sentence[(start + 1)..end].Trim();
        return word.Length is > 0 and <= GameLimits.MaximumShortLength && !string.IsNullOrWhiteSpace(sentence.Remove(start, end - start + 1)) ? word : null;
    }
}
