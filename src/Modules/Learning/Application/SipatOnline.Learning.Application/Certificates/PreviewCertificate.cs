using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The certificate as it will be issued, with a made-up participant.</summary>
public sealed class PreviewCertificate(CertificateTemplateDoor door, ICertificateTemplateStore store, ICertificatePdfRenderer renderer, TimeProvider clock)
    : IUseCase<CertificatePreviewQuery, byte[]>
{
    private static readonly string[] SampleSubjects =
        ["Segurança em primeiro lugar", "Ergonomia no dia a dia", "Saúde e bem-estar", "Prevenção de acidentes", "Primeiros socorros"];

    public async Task<Result<byte[]>> HandleAsync(CertificatePreviewQuery query, CancellationToken cancellationToken)
    {
        var asked = door.Company();
        if (!asked.IsSuccess) return asked.Error;
        var company = await store.CompanyAsync(asked.Value, cancellationToken);
        var personalized = await door.PersonalizedAsync(cancellationToken);
        var template = personalized ? await store.CurrentAsync(asked.Value, cancellationToken) : null;
        var logo = personalized ? company.Logo : null;
        var now = clock.GetUtcNow();
        var sample = new ParticipationCertificate(Guid.Empty, asked.Value, Guid.Empty, Guid.Empty, "Maria Aparecida da Silva",
            company.Name, "SIPAT " + now.Year, now.AddDays(-4), now, 50 * 60 * 1000, now, false, "",
            logo, template?.Id, template?.Pictures, SampleSubjects);
        return Result<byte[]>.Success(renderer.Render(sample));
    }
}
