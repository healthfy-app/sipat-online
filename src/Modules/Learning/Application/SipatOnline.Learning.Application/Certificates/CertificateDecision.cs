using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>What was decided of a certificate that was asked for.</summary>
/// <param name="Answer">The certificate, or why there is none.</param>
/// <param name="IsNew">It is still to be kept.</param>
public sealed record CertificateDecision(Result<ParticipationCertificate> Answer, bool IsNew)
{
    public static CertificateDecision Refused(DomainError error) => new(error, false);

    public static CertificateDecision Already(ParticipationCertificate certificate) =>
        new(Result<ParticipationCertificate>.Success(certificate), false);

    public static CertificateDecision Issue(ParticipationCertificate certificate) =>
        new(Result<ParticipationCertificate>.Success(certificate), true);
}
