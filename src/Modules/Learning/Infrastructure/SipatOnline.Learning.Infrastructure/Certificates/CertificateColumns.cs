using PdfSharp.Drawing;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>How the list of contents of a certificate is set: the letter, the columns and the lines in each one.</summary>
internal sealed record CertificateColumns(double Size, int Count, int Rows)
{
    /// <summary>The room between two columns.</summary>
    public const double Gap = 28;

    public XFont Font { get; } = CertificatePaper.Font(Size);

    public double RowHeight => Size + 6;

    /// <summary>The room of the check mark before each name.</summary>
    public double Mark => Size + 7;

    /// <summary>The names it holds.</summary>
    public int Places => Count * Rows;

    /// <summary>How wide a name may be.</summary>
    public double Room => (CertificatePaper.TextWidth - (Count - 1) * Gap) / Count - Mark;

    /// <summary>The columns these names need in this height, up to <paramref name="most"/>; none when not even one line fits.</summary>
    public static CertificateColumns? In(double height, double size, int most, int names)
    {
        var rows = (int)(height / (size + 6));
        return rows < 1 ? null : new CertificateColumns(size, Math.Min(most, (names + rows - 1) / rows), rows);
    }
}
