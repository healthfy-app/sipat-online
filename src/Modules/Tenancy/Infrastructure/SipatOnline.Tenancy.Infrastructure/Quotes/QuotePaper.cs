using PdfSharp.Drawing;
using PdfSharp.Fonts;
using PdfSharp.Pdf;
using QRCoder;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.Tenancy.Infrastructure.Quotes;

/// <summary>
/// The sheets the quote is drawn on, A4 and measured in millimetres from the top left, with the few marks it repeats.
/// Checks, numbers in circles and the QR code are shapes, sharp at any zoom and on paper. A text is placed by its baseline.
/// </summary>
internal sealed class QuotePaper : IDisposable
{
    public const double Height = 297, Left = 20, Right = 190, Width = Right - Left;

    /// <summary>Where the footer's room begins: nothing else is drawn below it.</summary>
    public const double Bottom = Height - 21;

    private const string Family = "SipatCertificate";
    /// <summary>Points in a millimetre.</summary>
    private const double Point = 72 / 25.4;
    private const double LineHeight = 1.35;
    /// <summary>The embedded Noto Sans is wider than the Helvetica the site's quote is measured for.</summary>
    private const double Fit = 0.93;

    private readonly PdfDocument document = new();
    private readonly List<XGraphics> sheets = [];
    private XGraphics graphics = null!;

    public QuotePaper(string title, string subject)
    {
        // sets the font resolver all the PDFs share
        if (GlobalFontSettings.FontResolver is null) _ = new CertificatePdfRenderer();
        document.Info.Title = title;
        document.Info.Subject = subject;
        document.Info.Author = "SIPAT Online";
        AddPage();
        PdfAccentGlyphs.Embed(graphics, Family);
        PdfAccentGlyphs.Embed(graphics, Family, bold: true);
    }

    public int Pages => sheets.Count;

    /// <summary>The page being drawn, from 1.</summary>
    public int Page { get; private set; }

    /// <summary>The height of a line of text of a size, in millimetres.</summary>
    public static double LineOf(double size) => size * LineHeight / Point;

    public void AddPage()
    {
        var page = document.AddPage();
        page.Width = XUnit.FromMillimeter(210);
        page.Height = XUnit.FromMillimeter(Height);
        sheets.Add(XGraphics.FromPdfPage(page));
        Turn(sheets.Count);
    }

    /// <summary>Goes to a page already begun.</summary>
    public void Turn(int page)
    {
        Page = page;
        graphics = sheets[page - 1];
    }

    /// <summary>Where the next part starts: here, or at the top of a new page when it does not fit above the footer.</summary>
    public double Room(double y, double needed)
    {
        if (y + needed <= Bottom) return y;
        AddPage();
        return Left;
    }

    public byte[] Save()
    {
        foreach (var sheet in sheets) sheet.Dispose();
        sheets.Clear();
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    public void Dispose()
    {
        foreach (var sheet in sheets) sheet.Dispose();
        document.Dispose();
    }

    public double Measure(string text, QuoteType type) => graphics.MeasureString(text, Font(type)).Width / Point;

    public void Write(string text, double x, double y, QuoteType type, XStringFormat? align = null) =>
        graphics.DrawString(text, Font(type), new XSolidBrush(type.Color), x * Point, y * Point, align ?? XStringFormats.BaseLineLeft);

    /// <summary>Writes a text wrapped to a width and gives the baseline of the line after it.</summary>
    public double Paragraph(string text, double x, double y, double width, QuoteType type)
    {
        foreach (var line in Wrap(text, width, type))
        {
            Write(line, x, y, type);
            y += LineOf(type.Size);
        }

        return y;
    }

    /// <summary>A text that opens an address.</summary>
    public void Link(string text, double x, double y, QuoteType type, string address)
    {
        Write(text, x, y, type);
        Area(x, y - 3.5, Measure(text, type), 5, address);
    }

    /// <summary>An area of the page that opens an address.</summary>
    public void Area(double x, double y, double width, double height, string address) =>
        document.Pages[Page - 1].AddWebLink(Box(x, y, width, height), address);

    /// <summary>A text flush with the right margin that goes to another page of the document.</summary>
    public void Pointer(string text, double y, QuoteType type, int page)
    {
        Write(text, Right, y, type, XStringFormats.BaseLineRight);
        var width = Measure(text, type);
        document.Pages[Page - 1].AddDocumentLink(Box(Right - width, y - 3.5, width, 5), page);
    }

    /// <summary>The small capitals over each part and each column.</summary>
    public void Label(string text, double x, double y, XStringFormat? align = null) =>
        Write(text.ToUpperInvariant(), x, y, new QuoteType(7, QuoteInk.Brand, true), align);

    /// <summary>A name and its value flush with the right margin: the name light, the value in its style.</summary>
    public void PairRight(string name, string value, double y, QuoteType type)
    {
        Write(value, Right, y, type, XStringFormats.BaseLineRight);
        Write(name, Right - Measure(value, type) - 1, y, new QuoteType(type.Size, QuoteInk.Muted), XStringFormats.BaseLineRight);
    }

    public void Rule(double y, double weight = 0.3) => Rule(y, QuoteInk.Line, weight);

    public void Rule(double y, XColor color, double weight) => Stroke(Left, y, Right, y, color, weight);

    public void Block(double x, double y, double width, double height, double radius, XColor color) =>
        graphics.DrawRoundedRectangle(new XSolidBrush(color), x * Point, y * Point, width * Point, height * Point, radius * 2 * Point, radius * 2 * Point);

    /// <summary>A check in the logo's green, its foot on the baseline of the text beside it.</summary>
    public void Check(double x, double y)
    {
        var pen = new XPen(QuoteInk.Leaf, 0.5 * Point) { LineCap = XLineCap.Round, LineJoin = XLineJoin.Round };
        graphics.DrawLines(pen, [At(x, y - 1.25), At(x + 0.9, y - 0.35), At(x + 2.6, y - 2.55)]);
    }

    /// <summary>A short grey line centred on x, where a plan lacks what the row says.</summary>
    public void Dash(double x, double y) => Stroke(x - 1.2, y, x + 1.2, y, QuoteInk.Line, 0.45);

    /// <summary>The plan's metal beside its name.</summary>
    public void Metal(CompanyPlan plan, double x, double y, double radius)
    {
        var (fill, edge) = QuoteInk.Metal(plan);
        graphics.DrawEllipse(new XPen(edge, 0.25 * Point), new XSolidBrush(fill), Circle(x, y, radius));
    }

    /// <summary>A step's number in a green circle centred on x, y.</summary>
    public void Badge(int number, double x, double y)
    {
        graphics.DrawEllipse(new XSolidBrush(QuoteInk.Brand), Circle(x, y, 2.2));
        Write($"{number}", x, y + 0.9, new QuoteType(7, QuoteInk.White, true), XStringFormats.BaseLineCenter);
    }

    public void Logo(double x, double y, double size)
    {
        using var stream = typeof(QuotePaper).Assembly.GetManifestResourceStream("quote-logo.png")
            ?? throw new InvalidOperationException("The logo of the quote is not in the assembly.");
        using var image = XImage.FromStream(stream);
        graphics.DrawImage(image, x * Point, y * Point, size * Point, size * Point);
    }

    /// <summary>
    /// The QR code of a text. Each row's dark modules are one rectangle, a hair taller than the row so no light seam shows
    /// between rows; the quiet zone is the caller's.
    /// </summary>
    public void QrCode(string text, double x, double y, double size)
    {
        using var generator = new QRCodeGenerator();
        using var code = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        // the matrix comes with its own quiet zone, four modules on each side
        const int quiet = 4;
        var count = code.ModuleMatrix.Count - quiet * 2;
        var cell = size / count;
        var ink = new XSolidBrush(QuoteInk.Ink);
        for (var row = 0; row < count; row++)
        {
            var start = -1;
            for (var column = 0; column <= count; column++)
            {
                var dark = column < count && code.ModuleMatrix[row + quiet][column + quiet];
                if (dark && start < 0) start = column;
                if (dark || start < 0) continue;
                graphics.DrawRectangle(ink, (x + start * cell) * Point, (y + row * cell) * Point, (column - start) * cell * Point, (cell + 0.02) * Point);
                start = -1;
            }
        }
    }

    private static XFont Font(QuoteType type) => new(Family, type.Size * Fit, type.Bold ? XFontStyleEx.Bold : XFontStyleEx.Regular);

    private static XPoint At(double x, double y) => new(x * Point, y * Point);

    private static XRect Circle(double x, double y, double radius) => new((x - radius) * Point, (y - radius) * Point, radius * 2 * Point, radius * 2 * Point);

    private PdfRectangle Box(double x, double y, double width, double height) =>
        new(graphics.Transformer.WorldToDefaultPage(new XRect(x * Point, y * Point, width * Point, height * Point)));

    private void Stroke(double fromX, double fromY, double toX, double toY, XColor color, double weight) =>
        graphics.DrawLine(new XPen(color, weight * Point), At(fromX, fromY), At(toX, toY));

    /// <summary>The lines of a text in a width; a word wider than the line is broken, as a long e-mail.</summary>
    private List<string> Wrap(string text, double width, QuoteType type)
    {
        List<string> lines = [];
        var line = string.Empty;
        foreach (var word in text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries))
        {
            var candidate = line.Length == 0 ? word : $"{line} {word}";
            if (Measure(candidate, type) <= width)
            {
                line = candidate;
                continue;
            }

            if (line.Length > 0) lines.Add(line);
            line = string.Empty;
            foreach (var rune in word.EnumerateRunes())
            {
                if (line.Length > 0 && Measure(line + rune, type) > width)
                {
                    lines.Add(line);
                    line = string.Empty;
                }

                line += rune;
            }
        }

        if (line.Length > 0) lines.Add(line);
        return lines;
    }
}
