using System.Globalization;
using PdfSharp.Drawing;
using PdfSharp.Pdf;
using SipatOnline.Infrastructure.Pdf;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The page a certificate is drawn on, A4 standing and measured in points from the top left, with its letter, its colors and
/// the marks its parts repeat.
/// </summary>
internal sealed class CertificatePaper : IDisposable
{
    /// <summary>The column the text is set in.</summary>
    public const double TextLeft = 52, TextWidth = 491;

    private const double Width = 595, Height = 842;
    private const string Family = "SipatCertificate";

    private readonly PdfDocument document = new();
    private readonly XGraphics graphics;

    public CertificatePaper(string title)
    {
        PdfFonts.Ensure();
        document.Info.Title = title;
        document.Info.Author = "SIPAT Online";
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(Width);
        page.Height = XUnit.FromPoint(Height);
        graphics = XGraphics.FromPdfPage(page);
        PdfAccentGlyphs.Embed(graphics, Family);
        PdfAccentGlyphs.Embed(graphics, Family, bold: true);
        graphics.DrawRectangle(XBrushes.White, 0, 0, Width, Height);
    }

    public XBrush Ink { get; } = new XSolidBrush(XColor.FromArgb(16, 45, 38));

    public XBrush Muted { get; } = new XSolidBrush(XColor.FromArgb(96, 112, 104));

    public XBrush Green { get; } = new XSolidBrush(XColor.FromArgb(20, 105, 75));

    public static XFont Font(double size, bool bold = false) => new(Family, size, bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    /// <summary>How tall a picture is when it is this wide.</summary>
    public static double HeightAt(double width, CertificateLogo picture)
    {
        using var stream = new MemoryStream(picture.Data);
        using var image = XImage.FromStream(stream);
        return width * image.PixelHeight / image.PixelWidth;
    }

    public double Measure(string text, XFont font) => graphics.MeasureString(text, font).Width;

    public void Write(string text, XFont font, XBrush brush, XRect box, XStringFormat place) => graphics.DrawString(text, font, brush, box, place);

    /// <summary>
    /// Writes a text centred in its column and inside its room, in a smaller letter when it needs more lines, and says how
    /// tall it came out.
    /// </summary>
    public double Block(string text, double top, double height, double preferredSize, XBrush? brush = null, bool bold = false)
    {
        for (var size = preferredSize; size >= 8; size--)
        {
            var font = Font(size, bold);
            var lineHeight = font.GetHeight();
            var lines = Wrap(text, font);
            if (lines.Count * lineHeight > height) continue;
            for (var index = 0; index < lines.Count; index++)
                Write(lines[index], font, brush ?? Ink, new XRect(TextLeft, top + index * lineHeight, TextWidth, lineHeight), XStringFormats.TopCenter);
            return lines.Count * lineHeight;
        }

        throw new InvalidOperationException("Certificate text exceeds its bounded layout.");
    }

    /// <summary>A picture inside a box: whole (the box keeps free room) or filling it (what does not fit is cut).</summary>
    public void Picture(CertificateLogo picture, XRect box, bool fill = false, bool round = false, bool right = false)
    {
        using var stream = new MemoryStream(picture.Data);
        using var image = XImage.FromStream(stream);
        var horizontal = box.Width / image.PixelWidth;
        var vertical = box.Height / image.PixelHeight;
        var scale = fill ? Math.Max(horizontal, vertical) : Math.Min(horizontal, vertical);
        var width = image.PixelWidth * scale;
        var height = image.PixelHeight * scale;
        var state = graphics.Save();
        if (round)
        {
            var circle = new XGraphicsPath();
            circle.AddEllipse(box);
            graphics.IntersectClip(circle);
        }
        else graphics.IntersectClip(box);
        graphics.DrawImage(image, box.X + (right ? box.Width - width : (box.Width - width) / 2), box.Y + (box.Height - height) / 2, width, height);
        graphics.Restore(state);
    }

    /// <summary>A circle filled with a color, inside a square whose side is <paramref name="size"/>.</summary>
    public void Disc(XBrush brush, double x, double y, double size) => graphics.DrawEllipse(brush, x, y, size, size);

    /// <summary>A white check mark on a green disc as tall as the letter beside it, whose line has this middle.</summary>
    public void Check(double x, double middle, double size)
    {
        var pen = new XPen(XColors.White, 1.3) { LineCap = XLineCap.Round, LineJoin = XLineJoin.Round };
        Disc(Green, x, middle - size / 2, size);
        graphics.DrawLines(pen, [new XPoint(x + size * 0.27, middle + size * 0.02), new XPoint(x + size * 0.44, middle + size * 0.19), new XPoint(x + size * 0.74, middle - size * 0.18)]);
    }

    /// <summary>A light line from side to side.</summary>
    public void Rule(double y) => graphics.DrawLine(new XPen(XColor.FromArgb(200, 214, 206), 0.6), 48, y, 547, y);

    public byte[] Save()
    {
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    public void Dispose()
    {
        graphics.Dispose();
        document.Dispose();
    }

    /// <summary>The lines of a text in the column; a word wider than it is broken, never inside a letter with its accents.</summary>
    private List<string> Wrap(string text, XFont font)
    {
        var lines = new List<string>();
        var line = "";
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (Measure(candidate, font) <= TextWidth) { line = candidate; continue; }
            if (line.Length > 0) { lines.Add(line); line = ""; }
            var elements = StringInfo.GetTextElementEnumerator(word);
            while (elements.MoveNext())
            {
                var element = elements.GetTextElement();
                if (Measure(line + element, font) > TextWidth && line.Length > 0)
                { lines.Add(line); line = ""; }
                line += element;
            }
        }

        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
