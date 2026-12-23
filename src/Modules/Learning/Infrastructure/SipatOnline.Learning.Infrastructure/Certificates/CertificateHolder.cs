using SipatOnline.Infrastructure.Sipats;
using SipatOnline.Learning.Application.Certificates;

namespace SipatOnline.Learning.Infrastructure.Certificates;

/// <summary>Whose certificate it is, of which company, and the pictures the company puts on it.</summary>
public sealed record CertificateHolder(Guid TenantId, Guid ParticipantId, string ParticipantName, string CompanyName,
    CertificateLogo? CompanyLogo, Guid? TemplateId)
{
    /// <summary>The certificate as it would be issued now: without a number and without a date.</summary>
    public ParticipationCertificate Certificate(SipatEventEntity sipat, CertifiedContents contents) =>
        new(Guid.Empty, TenantId, ParticipantId, sipat.Id, ParticipantName, CompanyName, sipat.Title, sipat.StartsAt, sipat.EndsAt,
            contents.DurationMilliseconds, default, contents.IsDemonstration, contents.Basis, CompanyLogo, TemplateId, Courses: contents.Titles);
}
