using System.Text;
using System.Text.RegularExpressions;

namespace SipatOnline.ArchitectureTests.Scoreboard;

/// <summary>
/// The sentences a C# file writes, as the portal's dictionary has them: pieces joined by a + are one sentence, and each value
/// put in the middle of one is "{}". A code, or a text of a single word, is not a sentence.
/// </summary>
internal static partial class Sentences
{
    public static IReadOnlyList<string> In(string file)
    {
        var code = Unsaid().Replace(file, "");
        var found = new List<string>();
        var end = 0;
        for (var at = code.IndexOf('"'); at >= 0; at = code.IndexOf('"', at))
        {
            var start = at > 0 && code[at - 1] == '$' ? at - 1 : at;
            var written = Literal(code, ref at, interpolated: start < at);
            if (found.Count > 0 && Join().IsMatch(code[end..start])) found[^1] += written;
            else found.Add(written);
            end = at;
        }

        return [.. found.Where(text => text.Trim().Contains(' ') && text.Any(char.IsLower))];
    }

    /// <summary>What the literal that opens here says; leaves <paramref name="at"/> right after it.</summary>
    private static string Literal(string code, ref int at, bool interpolated)
    {
        var written = new StringBuilder();
        for (at++; At(code, at) != '"'; at++)
        {
            if (code[at] == '\\')
            {
                written.Append(Regex.Unescape(code.Substring(at, 2)));
                at++;
            }
            else if (!interpolated || code[at] is not ('{' or '}'))
            {
                written.Append(code[at]);
            }
            else if (code[at + 1] == code[at])
            {
                // doubled, a brace is only a brace
                written.Append(code[at++]);
            }
            else
            {
                at = EndOfValue(code, at);
                written.Append("{}");
            }
        }

        at++;
        return written.ToString();
    }

    /// <summary>Where the value that opens at this brace closes, past the texts and the braces inside it.</summary>
    private static int EndOfValue(string code, int at)
    {
        for (var open = 0; ; at++)
        {
            if (At(code, at) == '"') at = code.IndexOf('"', at + 1);
            else if (code[at] == '{') open++;
            else if (code[at] == '}' && --open == 0) return at;
        }
    }

    private static char At(string code, int at) => at < code.Length
        ? code[at]
        : throw new FormatException("não achei onde um dos textos acaba; escreva-o entre aspas comuns, com \\ antes de cada aspa de dentro.");

    /// <summary>A comment, and a pattern to look for: nobody is told either.</summary>
    [GeneratedRegex(@"^\s*(//|\[GeneratedRegex\().*$", RegexOptions.Multiline)]
    private static partial Regex Unsaid();

    [GeneratedRegex(@"^\s*\+\s*$")]
    private static partial Regex Join();
}
