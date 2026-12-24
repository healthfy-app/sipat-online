using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// The operation corrects a sale it wrote down: the value, the people, the day, whether it came in, the note. The company
/// stays; a sale written for the wrong one is removed and written again.
/// </summary>
public sealed class ChangeDirectSale(OperationDesk operation, IDirectSaleStore sales, TimeProvider clock) : IUseCase<ChangeDirectSaleCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(ChangeDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return FinanceErrors.Forbidden;
        if (DirectSaleRules.Refusal(command.Terms, Brasilia.Today(clock)) is { } refusal) return refusal;
        if (await sales.FindAsync(command.Id, cancellationToken) is not { } sale) return FinanceErrors.SaleNotFound;

        var changed = sale with
        {
            Value = command.Terms.Value,
            People = command.Terms.People,
            Day = command.Terms.Day,
            Received = command.Terms.Received,
            Note = PlaceText.Clean(command.Terms.Note),
        };
        if (changed == sale) return Done.Success;
        return await operation.KeepAsync(
            token => sales.SaveAsync(changed, token),
            lines => lines.In(null, FinanceAuditActions.SaleChanged, FinanceAuditActions.Subject, sale.Id), cancellationToken);
    }
}
