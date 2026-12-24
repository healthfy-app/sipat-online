using System.Globalization;
using System.Text;

namespace SipatOnline.Engagement.Domain.Text;

/// <summary>
/// Finds the words the operation blocks inside a message, the way people try to get them through: with accents or
/// capitals, a letter repeated ("puuuta"), a number or sign in a letter's place ("m3rd@") or the letters apart
/// ("m e r d a", "m.e.r.d.a"). A short word blocks only as a whole word; one of five letters or more also blocks
/// inside a longer one. A phrase blocks when its words come one after the other, or written as one word: loose words of
/// the text are never put together to make a blocked one ("a cor no cartaz").
/// </summary>
public static class WordFilter
{
    private const int InsideFrom = 5;

    /// <summary>A word as it is compared: letters only, no accents, lower case, no letter twice in a row. Of a phrase, each word so, a space between.</summary>
    public static string Key(string? word) => string.Join(' ', Tokens(word ?? string.Empty));

    /// <summary>The blocked word found in the text (its key), or null.</summary>
    public static string? Find(string text, IReadOnlyCollection<string> keys)
    {
        if (keys.Count == 0) return null;
        var tokens = Tokens(text);
        return keys.FirstOrDefault(key => key.Length > 0 && IsIn(tokens, key));
    }

    private static bool IsIn(List<string> tokens, string key)
    {
        var words = key.Split(' ');
        return tokens.Exists(token => IsIn(token, words.Length == 1 ? key : Joined(words))) || (words.Length > 1 && Follow(tokens, words));
    }

    private static bool IsIn(string token, string word) => token == word || (word.Length >= InsideFrom && token.Contains(word, StringComparison.Ordinal));

    /// <summary>The words of the phrase come one after the other in the text.</summary>
    private static bool Follow(List<string> tokens, string[] words) =>
        Enumerable.Range(0, Math.Max(0, tokens.Count - words.Length + 1)).Any(start => tokens.Skip(start).Take(words.Length).SequenceEqual(words));

    /// <summary>The phrase written as one word, as a text with it would be read.</summary>
    private static string Joined(IEnumerable<string> words)
    {
        var joined = new StringBuilder();
        foreach (var letter in words.SelectMany(word => word)) Append(joined, letter);
        return joined.ToString();
    }

    private static List<string> Tokens(string text)
    {
        var tokens = new List<string>();
        var current = new StringBuilder();
        // letters written apart ("m e r d a") come as one-letter tokens in a row: they are read together
        var apart = new StringBuilder();

        void Close()
        {
            if (current.Length == 0) return;
            if (current.Length == 1)
            {
                Append(apart, current[0]);
            }
            else
            {
                CloseApart();
                tokens.Add(current.ToString());
            }

            current.Clear();
        }

        void CloseApart()
        {
            if (apart.Length > 1) tokens.Add(apart.ToString());
            apart.Clear();
        }

        foreach (var character in text.Normalize(NormalizationForm.FormKD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(character) == UnicodeCategory.NonSpacingMark) continue;
            var letter = Letter(character);
            if (letter == '\0') Close();
            else Append(current, letter);
        }

        Close();
        CloseApart();
        return tokens;
    }

    private static void Append(StringBuilder builder, char letter)
    {
        if (builder.Length == 0 || builder[^1] != letter) builder.Append(letter);
    }

    private static char Letter(char character)
    {
        var lower = char.ToLowerInvariant(character);
        if (lower is >= 'a' and <= 'z') return lower;
        return lower switch
        {
            '0' => 'o',
            '1' or '!' => 'i',
            '3' => 'e',
            '4' or '@' => 'a',
            '5' or '$' => 's',
            '7' => 't',
            // letters of other alphabets that look like ours
            'а' or 'α' => 'a',
            'е' or 'ε' => 'e',
            'о' or 'ο' => 'o',
            'р' or 'ρ' => 'p',
            'с' => 'c',
            'у' => 'y',
            'υ' => 'u',
            'х' or 'χ' => 'x',
            'і' or 'ι' or 'ı' => 'i',
            'м' => 'm',
            'т' or 'τ' => 't',
            'к' or 'κ' => 'k',
            'в' => 'b',
            'н' => 'h',
            'ѕ' => 's',
            'ԁ' => 'd',
            _ => '\0'
        };
    }
}
