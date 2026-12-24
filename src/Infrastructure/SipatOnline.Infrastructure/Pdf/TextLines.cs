using System.Globalization;

namespace SipatOnline.Infrastructure.Pdf;

/// <summary>Cuts a text into the lines of a column, between its words; only a word wider than the column is broken, as a long e-mail.</summary>
public static class TextLines
{
    /// <param name="fits">Whether a line is still inside the column.</param>
    public static List<string> Of(string text, Func<string, bool> fits)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (fits(candidate)) { line = candidate; continue; }
            if (line.Length > 0) lines.Add(line);
            line = Broken(word, lines, fits);
        }

        if (line.Length > 0) lines.Add(line);
        return lines;
    }

    /// <summary>A word that starts a line, cut wherever the column ends and never inside a letter with its accents. Gives back what is left of it, the line still open.</summary>
    private static string Broken(string word, List<string> lines, Func<string, bool> fits)
    {
        var line = "";
        var letters = StringInfo.GetTextElementEnumerator(word);
        while (letters.MoveNext())
        {
            var letter = letters.GetTextElement();
            if (line.Length > 0 && !fits(line + letter)) { lines.Add(line); line = ""; }
            line += letter;
        }

        return line;
    }
}
