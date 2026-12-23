using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The operation writes down a sale it made to a company outside the site. The answer is the sale's id.</summary>
public sealed class RegisterDirectSale(OperationDesk operation, IDirectSaleStore sales, IFinanceQueries finance, TimeProvider clock)
    : IUseCase<RegisterDirectSaleCommand, Guid>
{
    public async Task<Result<Guid>> HandleAsync(RegisterDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return FinanceErrors.Forbidden;
        if (DirectSaleRules.Refusal(command.Terms, FinanceCalendar.Today(clock)) is { } refusal) return refusal;
        if (await finance.CompanyAsync(command.CompanyId, cancellationToken) is not { } company)
            return FinanceErrors.CompanyNotFound;

        var sale = new DirectSale(Guid.NewGuid(), company.Id, company.Name, command.Terms.Value, command.Terms.People, command.Terms.Day,
            command.Terms.Received, DirectSaleRules.Note(command.Terms.Note), clock.GetUtcNow());
        var kept = await operation.KeepAsync(
            token => sales.AddAsync(sale, token),
            lines => lines.In(null, FinanceAuditActions.SaleRegistered, FinanceAuditActions.Subject, sale.Id), cancellationToken);
        return kept.Map(_ => sale.Id);
    }
}
