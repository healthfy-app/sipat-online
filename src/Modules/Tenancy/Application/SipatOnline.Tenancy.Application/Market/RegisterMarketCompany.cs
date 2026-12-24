using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Market;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// The operation writes down a company of the market. It always says where the information was read: a company with no
/// reference is not kept, so everything on the map can be checked.
/// </summary>
public sealed class RegisterMarketCompany(OperationDesk operation, IMarketCompanyStore store, TimeProvider clock)
    : IUseCase<RegisterMarketCompanyCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterMarketCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return TenancyErrors.MarketForbidden;

        var checkedCompany = MarketCompanyRules.Check(command.ToDraft(), clock.GetUtcNow());
        if (!checkedCompany.IsSuccess) return checkedCompany.Error;
        var company = checkedCompany.Value;
        var kept = await operation.KeepAsync(
            token => store.AddAsync([company], token),
            lines => lines.In(null, MarketAuditActions.Registered, MarketAuditActions.Subject, company.Id, company.Name), cancellationToken);
        return kept.Map(_ => company.Id);
    }
}
