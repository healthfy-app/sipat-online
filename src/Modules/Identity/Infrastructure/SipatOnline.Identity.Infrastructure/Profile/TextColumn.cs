using System.Globalization;
using System.Text;
using PdfSharp.Drawing;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>Cuts what a person wrote into the lines of a column: their own line breaks are kept, and a word wider than the column is broken.</summary>
internal sealed class TextColumn(XGraphics graphics, XFont font, double width)
{
    public List<string> LinesOf(string content)
    {
        var lines = new List<string>();
        foreach (var paragraph in Readable(content).Split('\n')) AddParagraph(lines, paragraph);
        return lines;
    }

    private void AddParagraph(List<string> lines, string paragraph)
    {
        var line = "";
        foreach (var word in paragraph.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (Fits(candidate)) { line = candidate; continue; }
            if (line.Length > 0) lines.Add(line);
            line = Broken(lines, word);
        }

        lines.Add(line);
    }

    /// <summary>A word that starts a line, cut wherever the column ends. Gives back what is left of it, the line still open.</summary>
    private string Broken(List<string> lines, string word)
    {
        var line = "";
        var elements = StringInfo.GetTextElementEnumerator(word);
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            if (line.Length > 0 && !Fits(line + element)) { lines.Add(line); line = ""; }
            line += element;
        }

        return line;
    }

    private bool Fits(string line) => graphics.MeasureString(line, font).Width <= width;

    /// <summary>The font has no emoji: one is said in words instead of leaving an empty box on the page.</summary>
    private static string Readable(string content)
    {
        var result = new StringBuilder(content.Length);
        var elements = StringInfo.GetTextElementEnumerator(content.ReplaceLineEndings("\n"));
        while (elements.MoveNext())
        {
            var element = elements.GetTextElement();
            var emoji = element.EnumerateRunes().Any(rune => rune.Value is >= 0x1F000 or (>= 0x2600 and <= 0x27BF) or 0xFE0F or 0x20E3);
            result.Append(emoji ? " (emoji) " : element);
        }

        return result.ToString();
    }
}
