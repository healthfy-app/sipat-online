using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The operation takes a company off its market: written by mistake, or one that became a client.</summary>
public sealed class RemoveMarketCompany(OperationDesk operation, IMarketCompanyStore store) : IUseCase<RemoveMarketCompanyCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveMarketCompanyCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return TenancyErrors.MarketForbidden;
        if (await store.FindAsync(command.Id, cancellationToken) is not { } company) return TenancyErrors.MarketNotFound;

        return await operation.KeepAsync(
            async token => await store.RemoveAsync(company.Id, token) ? Done.Success : TenancyErrors.MarketNotFound,
            (lines, _) => lines.In(null, MarketAuditActions.Removed, MarketAuditActions.Subject, company.Id, company.Name),
            cancellationToken);
    }
}
