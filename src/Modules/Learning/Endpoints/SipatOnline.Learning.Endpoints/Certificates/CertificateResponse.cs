using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Endpoints.Certificates;

/// <summary>What the participant's page shows of a certificate; the pictures are only in the PDF.</summary>
public sealed record CertificateResponse(Guid Id, string ParticipantName, string CompanyName, string EventTitle, DateTimeOffset StartsAt,
    DateTimeOffset EndsAt, long DurationMilliseconds, DateTimeOffset IssuedAt, bool IsDemonstration)
{
    public static CertificateResponse From(ParticipationCertificate certificate) => new(certificate.Id, certificate.ParticipantName,
        certificate.CompanyName, certificate.EventTitle, certificate.StartsAt, certificate.EndsAt, certificate.DurationMilliseconds,
        certificate.IssuedAt, certificate.IsDemonstration);
}
