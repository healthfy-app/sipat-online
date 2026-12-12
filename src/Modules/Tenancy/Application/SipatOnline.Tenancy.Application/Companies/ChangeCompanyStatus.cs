using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator turns a company off or back on. An inactive company keeps everything it has, but its address stops answering:
/// nobody signs in, nobody watches, and the next run of the certificate script takes its host off the HTTPS certificate.
/// Turning it back on brings all of it back.
/// </summary>
public sealed class ChangeCompanyStatus(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyStatusCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanyStatusCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.StatusForbidden);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<bool>.Failure(TenancyErrors.StatusNotFound);

        if (company.IsActive != command.IsActive)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.IsActive ? "tenant.reactivated" : "tenant.deactivated", clock,
                cancellationToken);
            // the store makes the address cache forget the company, so the change holds from the next request
            await companies.SaveAsync(company with { IsActive = command.IsActive }, cancellationToken);
        }

        return Result<bool>.Success(command.IsActive);
    }
}
