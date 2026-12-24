using PdfSharp.Drawing;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The top of a certificate, all of it the company's: its cover with the emblem on the lower edge or, with no cover, the
/// emblem in the centre and the logo on the right.
/// </summary>
internal static class CertificateHeadPdf
{
    /// <summary>The cover is this wide, and never taller than this: what passes is cut.</summary>
    private const double CoverWidth = 523, TallestCover = 140;

    /// <summary>
    /// Draws it and says where the text starts: under the logos, the cover or the emblem, and a little lower when the
    /// certificate lists no contents.
    /// </summary>
    public static double Draw(CertificatePaper paper, ParticipationCertificate certificate, bool listsContents)
    {
        var emblem = certificate.Template?.Emblem;
        if (certificate.Template?.Cover is { } cover)
        {
            var under = Covered(paper, cover, emblem);
            if (listsContents) return under;
            return under + (emblem is null ? 40 : 20);
        }

        if (certificate.CompanyLogo is { } logo) paper.Picture(logo, new XRect(375, 50, 180, 58), right: true);
        if (emblem is not null) paper.Picture(emblem, new XRect(268.5, 50, 58, 58));
        return listsContents ? 150 : 190;
    }

    private static double Covered(CertificatePaper paper, CertificateLogo cover, CertificateLogo? emblem)
    {
        // the cover is as tall as its own shape asks for at the full width, so a wide band is never cut at its ends;
        // only what passes the tallest band is cut
        var height = Math.Min(TallestCover, CertificatePaper.HeightAt(CoverWidth, cover));
        paper.Picture(cover, new XRect(36, 28, CoverWidth, height), fill: true);
        // how much higher than the tallest band the cover ends
        var raised = TallestCover - height;
        if (emblem is null) return 200 - raised / 2;

        // the emblem sits on the lower edge of the cover, on a white disc
        paper.Disc(XBrushes.White, 259.5, 130 - raised, 76);
        paper.Picture(emblem, new XRect(263.5, 134 - raised, 68, 68), round: true);
        return 230 - raised / 2;
    }
}
