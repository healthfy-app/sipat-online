using PdfSharp.Drawing;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The contents the participant concluded, each with its check mark: one column while they fit, then two or three. What
/// still does not fit is counted in the last place, and a name wider than its column is cut short.
/// </summary>
internal static class CertificateContentsPdf
{
    /// <summary>Where the list ends at most, and the room of its heading.</summary>
    private const double Bottom = 690, HeadingHeight = 18;

    public static void Draw(CertificatePaper paper, IReadOnlyList<string> contents, double top)
    {
        // long names above may have left no room for even one line: the certificate goes out without the list
        if (Bottom - top < HeadingHeight + 15) return;
        paper.Write("CONTEÚDOS CONCLUÍDOS", CertificatePaper.Font(8, bold: true), paper.Green,
            new XRect(CertificatePaper.TextLeft, top, CertificatePaper.TextWidth, 11), XStringFormats.TopCenter);
        top += HeadingHeight;
        if (Fitting(paper, contents, Bottom - top) is { } columns) List(paper, contents, columns, top);
    }

    /// <summary>
    /// How the list is set: fewer columns first (a single list reads best), each from the largest letter down, until every
    /// name fits whole. When none does, the smallest letter in as many columns as there may be. None: not even one line fits.
    /// </summary>
    private static CertificateColumns? Fitting(CertificatePaper paper, IReadOnlyList<string> contents, double height)
    {
        foreach (var most in (int[])[1, 2, 3])
        {
            foreach (var size in (double[])[13, 12, 11, 10])
            {
                if (CertificateColumns.In(height, size, most, contents.Count) is { } columns && columns.Places >= contents.Count &&
                    contents.All(name => paper.Measure(name, columns.Font) <= columns.Room)) return columns;
            }
        }

        return CertificateColumns.In(height, 9, 3, contents.Count);
    }

    private static void List(CertificatePaper paper, IReadOnlyList<string> contents, CertificateColumns columns, double top)
    {
        // the last place says how many more there are
        var more = contents.Count > columns.Places ? contents.Count - (columns.Places - 1) : 0;
        string[] names = [.. (more == 0 ? contents : [.. contents.Take(columns.Places - 1), $"e mais {more}"]).Select(name => Short(paper, name, columns))];
        var (count, size, mark) = (columns.Count, columns.Size, columns.Mark);
        var columnWidth = names.Max(name => paper.Measure(name, columns.Font)) + mark;
        var perColumn = (names.Length + count - 1) / count;
        var left = CertificatePaper.TextLeft + (CertificatePaper.TextWidth - (count * columnWidth + (count - 1) * CertificateColumns.Gap)) / 2;
        for (var index = 0; index < names.Length; index++)
        {
            var x = left + index / perColumn * (columnWidth + CertificateColumns.Gap);
            var y = top + index % perColumn * columns.RowHeight;
            if (more == 0 || index < names.Length - 1) paper.Check(x, y + columns.RowHeight / 2, size);
            paper.Write(names[index], columns.Font, paper.Ink, new XRect(x + mark, y, columnWidth - mark, columns.RowHeight), XStringFormats.CenterLeft);
        }
    }

    private static string Short(CertificatePaper paper, string name, CertificateColumns columns)
    {
        while (name.Length > 2 && paper.Measure(name, columns.Font) > columns.Room) name = name[..^2].TrimEnd() + "…";
        return name;
    }
}
