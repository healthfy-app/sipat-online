using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Certificates;

namespace SipatOnline.Learning.Application.Certificates.Templates;

/// <summary>The certificate as it will be issued, with a made-up participant.</summary>
public sealed class PreviewCertificate(CertificateTemplateDoor door, ICertificateTemplateStore store, ICertificatePdfRenderer renderer, TimeProvider clock)
    : IUseCase<CertificatePreviewQuery, byte[]>
{
    public async Task<Result<byte[]>> HandleAsync(CertificatePreviewQuery query, CancellationToken cancellationToken)
    {
        var asked = door.Company();
        if (!asked.IsSuccess) return asked.Error;
        var company = await store.CompanyAsync(asked.Value, cancellationToken);
        var personalized = await door.PersonalizedAsync(cancellationToken);
        var template = personalized ? await store.CurrentAsync(asked.Value, cancellationToken) : null;
        var logo = personalized ? company.Logo : null;
        var now = clock.GetUtcNow();
        var sample = new ParticipationCertificate(Guid.Empty, asked.Value, Guid.Empty, Guid.Empty, CertificateWords.SampleHolder,
            company.Name, CertificateWords.SampleTraining(now.Year), now.AddDays(-4), now, 50 * 60 * 1000, now, false, "",
            logo, template?.Id, template?.Pictures, CertificateWords.SampleSubjects);
        return Result<byte[]>.Success(renderer.Render(sample));
    }
}
