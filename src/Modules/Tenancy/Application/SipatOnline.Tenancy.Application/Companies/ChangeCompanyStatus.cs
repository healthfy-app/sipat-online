using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator turns a company off or back on. An inactive company keeps everything it has, but its address stops answering:
/// nobody signs in, nobody watches, and the next run of the certificate script takes its host off the HTTPS certificate.
/// Turning it back on brings all of it back. A company of the site that asked to come in before it paid has an entry as well,
/// which follows.
/// </summary>
public sealed class ChangeCompanyStatus(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    EntryDoor door, TimeProvider clock) : IUseCase<ChangeCompanyStatusCommand, bool>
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

        // asked again after a failure halfway, the company is already as it was wanted and its entry may not be
        await door.FollowAsync(company.Id, command.IsActive, actor.UserId ?? "system", cancellationToken);

        return Result<bool>.Success(command.IsActive);
    }
}
