using System.Text;

namespace SipatOnline.Learning.Domain.Games;

/// <summary>A word as it goes on the board of the word games: capital letters alone, without accents, spaces or hyphens.</summary>
public static class BoardWord
{
    public static string Of(string word) =>
        string.Concat(word.Normalize(NormalizationForm.FormD).Where(char.IsAsciiLetter)).ToUpperInvariant();
}
