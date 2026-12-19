using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operation turns the prize draw at the end of each training on or off for a company. It starts off: no company has
/// to have one. Off, the draws already made stay kept, and nobody of the company sees them.
/// </summary>
public sealed class ChangeCompanyDraw(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyDrawCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanyDrawCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.DrawForbidden);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<bool>.Failure(TenancyErrors.DrawNotFound);

        if (company.DrawEnabled != command.Enabled)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.Enabled ? "tenant.draw.enabled" : "tenant.draw.disabled", clock,
                cancellationToken);
            await companies.SaveAsync(company with { DrawEnabled = command.Enabled }, cancellationToken);
        }

        return Result<bool>.Success(command.Enabled);
    }
}
