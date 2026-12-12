using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// The operation corrects a sale it wrote down: the value, the people, the day, whether it came in, the note. The company
/// stays; a sale written for the wrong one is removed and written again.
/// </summary>
public sealed class ChangeDirectSale(ICurrentActor actor, ITenantContext tenantContext, IDirectSaleStore sales, IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangeDirectSaleCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(ChangeDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(FinanceErrors.Forbidden);
        if (DirectSaleRules.Refusal(command.Terms, FinanceCalendar.Today(clock)) is { } refusal) return Result<bool>.Failure(refusal);
        if (await sales.FindAsync(command.Id, cancellationToken) is not { } sale) return Result<bool>.Failure(FinanceErrors.SaleNotFound);

        var changed = sale with
        {
            Value = command.Terms.Value,
            People = command.Terms.People,
            Day = command.Terms.Day,
            Received = command.Terms.Received,
            Note = DirectSaleRules.Note(command.Terms.Note),
        };
        if (changed != sale)
        {
            await audit.WriteSaleChangeAsync(actor, sale.Id, "finance.sale.changed", clock, cancellationToken);
            await sales.SaveAsync(changed, cancellationToken);
        }

        return Result<bool>.Success(true);
    }
}
