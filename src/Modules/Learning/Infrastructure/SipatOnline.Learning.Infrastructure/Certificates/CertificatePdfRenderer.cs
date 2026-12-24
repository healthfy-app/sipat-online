using SipatOnline.Learning.Application.Certificates;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>Draws a certificate on one A4 page: the company's pictures, what it says, the contents concluded and the foot.</summary>
public sealed class CertificatePdfRenderer : ICertificatePdfRenderer
{
    public byte[] Render(ParticipationCertificate certificate)
    {
        // a certificate issued before the contents were listed has none
        var contents = certificate.Courses is { Count: > 0 } listed ? listed : null;
        using var paper = new CertificatePaper($"Certificado de participação - {certificate.EventTitle}");
        var top = CertificateHeadPdf.Draw(paper, certificate, listsContents: contents is not null);
        top = CertificateTextPdf.Draw(paper, certificate, top);
        if (contents is not null) CertificateContentsPdf.Draw(paper, contents, top);
        CertificateFootPdf.Draw(paper, certificate);
        return paper.Save();
    }
}
