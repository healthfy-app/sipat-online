using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Certificates;

public sealed class GetCertificateTemplate(ICertificateTemplateStore store) : IUseCase<CertificateTemplateQuery, CertificateTemplateView>
{
    public async Task<Result<CertificateTemplateView>> HandleAsync(CertificateTemplateQuery command, CancellationToken cancellationToken) =>
        Result<CertificateTemplateView>.Success(new CertificateTemplateView(
            await store.CurrentAsync(command.CompanyId, cancellationToken), await store.LogoSizeAsync(command.CompanyId, cancellationToken)));
}
