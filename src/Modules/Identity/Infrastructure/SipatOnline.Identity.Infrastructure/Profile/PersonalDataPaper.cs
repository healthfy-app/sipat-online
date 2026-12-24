using PdfSharp.Drawing;
using PdfSharp.Pdf;
using SipatOnline.Infrastructure.Pdf;

namespace SipatOnline.Identity.Infrastructure.Profile;

/// <summary>
/// The sheets a person's own data is written on: A4, one column, and a cursor that only goes down. What does not fit goes on
/// in a new sheet, and each one says its number at the foot.
/// </summary>
internal sealed class PersonalDataPaper : IDisposable
{
    private const double Width = 595, Height = 842, Margin = 48, Bottom = Height - 64, Column = Width - Margin * 2;
    private const string Family = "SipatCertificate";

    private readonly XSolidBrush ink = new(XColor.FromArgb(16, 45, 38));
    private readonly XSolidBrush green = new(XColor.FromArgb(20, 105, 75));
    private readonly XSolidBrush muted = new(XColor.FromArgb(90, 105, 100));
    private readonly PdfDocument document = new();
    private readonly Func<int, string> foot;
    private readonly XFont title, heading, text, strong, small;
    private XGraphics? graphics;
    private double y;

    /// <param name="name">What the document is called where the file is opened.</param>
    /// <param name="foot">What the foot of a sheet says, by its number.</param>
    public PersonalDataPaper(string name, Func<int, string> foot)
    {
        PdfFonts.Ensure();
        document.Info.Title = name;
        document.Info.Author = "SIPAT Online";
        this.foot = foot;
        title = new XFont(Family, 24, XFontStyleEx.Bold);
        heading = new XFont(Family, 14, XFontStyleEx.Bold);
        text = new XFont(Family, 11);
        strong = new XFont(Family, 11, XFontStyleEx.Bold);
        small = new XFont(Family, 9);
        NewPage();
    }

    public void Title(string content) => Write(content, title, ink);

    public void Note(string content) => Write(content, text, muted);

    public void Section(string name)
    {
        // a heading never stays alone at the foot of a page
        if (y + 80 > Bottom) NewPage();
        else y += 18;
        Write(name, heading, green);
        graphics!.DrawLine(new XPen(XColor.FromArgb(200, 214, 206), 0.6), Margin, y + 3, Margin + Column, y + 3);
        y += 10;
    }

    /// <summary>One fact, its name on the left. What the person does not have takes no line.</summary>
    public void Line(string label, string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return;
        if (y + 20 > Bottom) NewPage();
        graphics!.DrawString(label, text, muted, new XRect(Margin, y, 180, 16), XStringFormats.TopLeft);
        Write(value, strong, ink, Margin + 190, Column - 190);
        y += 4;
    }

    /// <summary>Something the person wrote, under when and where.</summary>
    public void Entry(string about, string body)
    {
        if (y + 34 > Bottom) NewPage();
        Write(about, small, muted);
        Write(body, text, ink);
        y += 8;
    }

    public byte[] Save()
    {
        graphics!.Dispose();
        using var output = new MemoryStream();
        document.Save(output, false);
        return output.ToArray();
    }

    public void Dispose()
    {
        graphics?.Dispose();
        document.Dispose();
    }

    private void NewPage()
    {
        graphics?.Dispose();
        var page = document.AddPage();
        page.Width = XUnit.FromPoint(Width);
        page.Height = XUnit.FromPoint(Height);
        graphics = XGraphics.FromPdfPage(page);
        if (document.PageCount == 1)
        {
            PdfAccentGlyphs.Embed(graphics, Family);
            PdfAccentGlyphs.Embed(graphics, Family, bold: true);
        }

        graphics.DrawString(foot(document.PageCount), small, muted, new XRect(Margin, Height - 44, Column, 14), XStringFormats.TopCenter);
        y = Margin;
    }

    private void Write(string content, XFont font, XBrush brush, double x = Margin, double width = Column)
    {
        var lineHeight = font.GetHeight();
        foreach (var line in new TextColumn(graphics!, font, width).LinesOf(content))
        {
            if (y + lineHeight > Bottom) NewPage();
            graphics!.DrawString(line, font, brush, new XRect(x, y, width, lineHeight), XStringFormats.TopLeft);
            y += lineHeight;
        }
    }
}
