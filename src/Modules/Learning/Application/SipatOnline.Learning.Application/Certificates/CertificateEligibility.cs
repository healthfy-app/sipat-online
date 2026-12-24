using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>A training of the participant on their page of certificates: how far they are, and the certificate once they have it.</summary>
public sealed record CertificateEligibility(Guid SipatEventId, string EventTitle, int TotalCourses,
    int CompletedCourses, bool IsEligible, ParticipationCertificate? Certificate, bool HasCompanyLogo,
    DateTimeOffset StartsAt = default, DateTimeOffset EndsAt = default)
{
    public static CertificateEligibility From(CertificateCandidate candidate)
    {
        var snapshot = candidate.Snapshot;
        return new(snapshot.SipatEventId, snapshot.EventTitle, candidate.TotalCourses, candidate.CompletedCourses, candidate.IsEligible,
            candidate.IsIssued ? snapshot : null, snapshot.CompanyLogo is not null, snapshot.StartsAt, snapshot.EndsAt);
    }
}
