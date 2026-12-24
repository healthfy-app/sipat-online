using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Learning.Application.Reach;

namespace SipatOnline.Learning.Application.Certificates.Pictures;

/// <summary>The operation sets the logo of a company's certificates, when the company's plan has the personalized certificate.</summary>
public sealed class SetCertificateLogo(CompanyLearningAccess companies, ICompanyPlans plans, ICertificatePictures pictures,
    ICertificateLogoStore logos, AuditedChange changes, AuditLines lines) : IUseCase<SetCertificateLogoCommand, CertificateLogoStatus>
{
    public async Task<Result<CertificateLogoStatus>> HandleAsync(SetCertificateLogoCommand command, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(command.CompanyId, cancellationToken) is { } refused) return refused;
        if (!CompanyCapabilities.For(await plans.GetAsync(command.CompanyId, cancellationToken)).CustomCertificate)
            return CertificateLogoErrors.PlanRequired;
        if (command.Data is not { } data) return CertificateLogoErrors.TooLarge;
        if (!pictures.TakesLogo(command.CompanyId, data, command.ContentType)) return CertificateLogoErrors.Invalid;

        return await changes.RunAsync(
            async token =>
            {
                await logos.SetAsync(command.CompanyId, data, token);
                return Result<CertificateLogoStatus>.Success(new(true));
            },
            _ => lines.In(new TenantId(command.CompanyId), "learning.certificate.logo.updated", "tenant", command.CompanyId),
            cancellationToken);
    }
}
