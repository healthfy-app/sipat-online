using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>Whose certificate it is, of which company, and what the company put on its certificates.</summary>
public sealed record CertificateHolder(
    Guid TenantId,
    Guid ParticipantId,
    string ParticipantName,
    string CompanyName,
    CompanyPlan Plan,
    CertificateLogo? CompanyLogo,
    Guid? TemplateId)
{
    /// <summary>
    /// The certificate as it would be issued now: without a number and without a date. Every plan gives the standard one;
    /// the company's logo and pictures on it (the personalized certificate) are Ouro and above.
    /// </summary>
    public ParticipationCertificate Certificate(CertifiedTraining training, CertifiedContents contents)
    {
        var personalized = CompanyCapabilities.For(Plan).CustomCertificate;
        return new(Guid.Empty, TenantId, ParticipantId, training.Id, ParticipantName, CompanyName, training.Title, training.StartsAt, training.EndsAt,
            contents.DurationMilliseconds, default, contents.IsDemonstration, contents.Basis,
            personalized ? CompanyLogo : null, personalized ? TemplateId : null, Courses: contents.Titles);
    }
}
