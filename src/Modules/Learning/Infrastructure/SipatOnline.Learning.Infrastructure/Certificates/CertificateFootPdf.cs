using System.Globalization;
using PdfSharp.Drawing;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>
/// The foot of a certificate: the issue date on the left and the code on the right, then the company's picture or, on a
/// demonstration, the notice that it proves nothing, and the last line of every certificate.
/// </summary>
internal static class CertificateFootPdf
{
    public static void Draw(CertificatePaper paper, ParticipationCertificate certificate)
    {
        var small = CertificatePaper.Font(9);
        var label = CertificatePaper.Font(8);
        paper.Rule(706);
        paper.Write("EMITIDO EM", label, paper.Muted, new XRect(48, 718, 200, 12), XStringFormats.TopLeft);
        // the day in Brasília: a certificate issued at 22h must not carry the next day
        paper.Write(Brasilia.DateOf(certificate.IssuedAt).ToString("dd/MM/yyyy", CultureInfo.InvariantCulture), CertificatePaper.Font(12), paper.Ink,
            new XRect(48, 731, 200, 18), XStringFormats.TopLeft);
        paper.Write("IDENTIFICADOR", label, paper.Muted, new XRect(297, 718, 250, 12), XStringFormats.TopRight);
        paper.Write(certificate.Id.ToString("D"), small, paper.Ink, new XRect(297, 734, 250, 14), XStringFormats.TopRight);
        if (certificate.IsDemonstration)
        {
            paper.Write("Demonstração de software.", small, paper.Muted, new XRect(97.5, 766, 400, 14), XStringFormats.TopCenter);
            paper.Write("Não comprova participação oficial ou capacitação regulamentada.", small, paper.Muted, new XRect(97.5, 779, 400, 14), XStringFormats.TopCenter);
        }
        else if (PictureOf(certificate) is { } picture) paper.Picture(picture, new XRect(197.5, 760, 200, 42));

        paper.Write("SIPAT Online · Documento de participação, sem assinatura ou habilitação profissional presumida.",
            small, paper.Muted, new XRect(30, 812, 535, 14), XStringFormats.TopCenter);
    }

    /// <summary>The picture of the foot: the company's own or, when a cover took the place of its logo, the logo.</summary>
    private static CertificateLogo? PictureOf(ParticipationCertificate certificate) =>
        certificate.Template?.Footer ?? (certificate.Template?.Cover is null ? null : certificate.CompanyLogo);
}
