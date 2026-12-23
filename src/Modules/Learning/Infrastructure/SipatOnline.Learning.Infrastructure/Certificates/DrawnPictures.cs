using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>The pictures a certificate is drawn with.</summary>
/// <param name="CompletedLater">Some of them came after it was issued.</param>
public sealed record DrawnPictures(CertificateTemplate? Template, bool CompletedLater)
{
    public ParticipationCertificate On(ParticipationCertificate certificate) =>
        certificate with { Template = Template, PicturesCompleted = CompletedLater };
}
