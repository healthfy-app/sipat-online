namespace SipatOnline.Learning.Application.Certificates;

/// <summary>
/// The certificate a participant has, or would have now, of one training. One that was not issued yet has no date
/// (<paramref name="Snapshot"/>'s <see cref="ParticipationCertificate.IssuedAt"/> is the default).
/// </summary>
public sealed record CertificateCandidate(ParticipationCertificate Snapshot, int TotalCourses,
    int CompletedCourses, bool IsEligible)
{
    public bool IsIssued => Snapshot.IssuedAt != default;
}
