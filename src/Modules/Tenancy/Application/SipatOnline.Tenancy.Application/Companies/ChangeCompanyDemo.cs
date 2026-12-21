using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>
/// The operator says whether a company is a demonstration. Nothing changes for its people; the operation stops counting
/// it as a client.
/// </summary>
public sealed class ChangeCompanyDemo(ICurrentActor actor, ITenantContext tenantContext, ICompanySettingsStore companies, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeCompanyDemoCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeCompanyDemoCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(TenancyErrors.DemoForbidden);
        if (await companies.FindAsync(command.CompanyId, cancellationToken) is not { } company)
            return Result<bool>.Failure(TenancyErrors.DemoNotFound);

        if (company.IsDemo != command.IsDemo)
        {
            await audit.WriteCompanyChangeAsync(actor, company.Id, command.IsDemo ? "tenant.demo.marked" : "tenant.demo.unmarked", clock, cancellationToken);
            // a second demonstration of the same partner: refused by the database, answered as a conflict
            var saved = await companies.TrySaveAsync(company with { IsDemo = command.IsDemo }, cancellationToken);
            if (!saved.IsSuccess) return saved;
        }

        return Result<bool>.Success(command.IsDemo);
    }
}
