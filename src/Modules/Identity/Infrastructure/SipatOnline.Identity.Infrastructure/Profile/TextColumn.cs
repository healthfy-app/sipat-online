using System.Globalization;
using System.Text;
using PdfSharp.Drawing;
using SipatOnline.Infrastructure.Pdf;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>Cuts what a person wrote into the lines of a column, with their own line breaks kept.</summary>
internal sealed class TextColumn(XGraphics graphics, XFont font, double width)
{
    /// <summary>A line the person left empty stays empty.</summary>
    public IEnumerable<string> LinesOf(string content) =>
        Readable(content).Split('\n').SelectMany(paragraph => TextLines.Of(paragraph, Fits).DefaultIfEmpty(""));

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
