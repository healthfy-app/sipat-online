using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Learning.Application.Certificates;

/// <summary>The operation sets the logo of a company's certificates, when the company's plan has the personalized certificate.</summary>
public sealed class SetCertificateLogo(CompanyLearningAccess companies, ICompanyPlans plans, ICertificatePictures pictures,
    ICertificateLogoStore logos, IApplicationUnitOfWork unitOfWork, DistributionAudit audit) : IUseCase<SetCertificateLogoCommand, CertificateLogoStatus>
{
    public async Task<Result<CertificateLogoStatus>> HandleAsync(SetCertificateLogoCommand command, CancellationToken cancellationToken)
    {
        if (await companies.RefuseAsync(command.CompanyId, cancellationToken) is { } refused) return refused;
        if (!CompanyCapabilities.For(await plans.GetAsync(command.CompanyId, cancellationToken)).CustomCertificate)
            return CertificateLogoErrors.PlanRequired;
        if (command.Data is not { } data) return CertificateLogoErrors.TooLarge;
        if (!pictures.TakesLogo(command.CompanyId, data, command.ContentType)) return CertificateLogoErrors.Invalid;

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        await logos.SetAsync(command.CompanyId, data, cancellationToken);
        await audit.WriteAsync(new AuditRecord(audit.UserId!, new TenantId(command.CompanyId), "learning.certificate.logo.updated",
            "tenant", command.CompanyId.ToString("D"), audit.Now), cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<CertificateLogoStatus>.Success(new(true));
    }
}
