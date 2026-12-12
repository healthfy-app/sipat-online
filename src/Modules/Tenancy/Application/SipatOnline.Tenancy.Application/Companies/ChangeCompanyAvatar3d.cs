using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator turns the 3D character off or back on for a company. On, as every company starts, each person's avatar is
/// alive where the device draws it; off, it is its picture. What each person chose stays as it is.
/// </summary>
public sealed class ChangeCompanyAvatar3d(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyAvatar3dCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanyAvatar3dCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.Avatar3dForbidden);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<bool>.Failure(TenancyErrors.Avatar3dNotFound);

        // the company keeps whether it is off: the switch asked for on while it is off, or the other way around, is a change
        if (company.Avatar3dDisabled == command.Enabled)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.Enabled ? "tenant.avatar_3d.enabled" : "tenant.avatar_3d.disabled", clock,
                cancellationToken);
            await companies.SaveAsync(company with { Avatar3dDisabled = !command.Enabled }, cancellationToken);
        }

        return Result<bool>.Success(command.Enabled);
    }
}
