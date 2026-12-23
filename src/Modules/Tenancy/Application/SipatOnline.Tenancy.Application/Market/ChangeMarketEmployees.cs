using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation learned how many people work at a company of the market, and writes it down. No public list says it.</summary>
public sealed class ChangeMarketEmployees(ICurrentActor actor, ITenantContext tenantContext, IMarketCompanyStore store)
    : IUseCase<ChangeMarketEmployeesCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeMarketEmployeesCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return TenancyErrors.MarketForbidden;
        if (command.Employees is < 1 or > MarketCompanyRules.MostEmployees) return TenancyErrors.MarketFiguresInvalid;

        return await store.ChangeEmployeesAsync(command.Id, command.Employees, MarketCompanyRules.SizeOf(command.Employees), cancellationToken)
            ? Done.Success
            : TenancyErrors.MarketNotFound;
    }
}
