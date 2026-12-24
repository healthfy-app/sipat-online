using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The pictures a certificate is drawn with.</summary>
/// <param name="CompletedLater">Some of them came after it was issued: the PDF saved in the archive does not have them.</param>
public sealed record DrawnPictures(CertificateTemplate? Template, bool CompletedLater)
{
    public ParticipationCertificate On(ParticipationCertificate certificate) => certificate with { Template = Template };
}
