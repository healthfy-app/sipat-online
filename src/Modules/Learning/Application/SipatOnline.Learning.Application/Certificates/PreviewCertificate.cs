using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificate as it will be issued, with a made-up participant.</summary>
public sealed class PreviewCertificate(ICertificateTemplateStore store, ICompanyPlans plans, ICertificatePdfRenderer renderer, TimeProvider clock)
    : IUseCase<CertificatePreviewQuery, byte[]>
{
    private static readonly string[] SampleSubjects =
        ["Segurança em primeiro lugar", "Ergonomia no dia a dia", "Saúde e bem-estar", "Prevenção de acidentes", "Primeiros socorros"];

    public async Task<Result<byte[]>> HandleAsync(CertificatePreviewQuery command, CancellationToken cancellationToken)
    {
        var company = await store.CompanyAsync(command.CompanyId, cancellationToken);
        var personalized = (await plans.CapabilitiesAsync(cancellationToken)).CustomCertificate;
        var template = personalized ? await store.CurrentAsync(command.CompanyId, cancellationToken) : null;
        var logo = personalized ? company.Logo : null;
        var now = clock.GetUtcNow();
        var sample = new ParticipationCertificate(Guid.Empty, command.CompanyId, Guid.Empty, Guid.Empty, "Maria Aparecida da Silva",
            company.Name, "SIPAT " + now.Year, now.AddDays(-4), now, 50 * 60 * 1000, now, false, "",
            logo, template?.Id, template?.Pictures, SampleSubjects);
        return Result<byte[]>.Success(renderer.Render(sample));
    }
}
