using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The operation takes away a sale it wrote down by mistake. The record of who did it stays.</summary>
public sealed class RemoveDirectSale(OperationDesk operation, IDirectSaleStore sales) : IUseCase<RemoveDirectSaleCommand, Done>
{
    public async Task<Result<Done>> HandleAsync(RemoveDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!operation.IsAsking) return FinanceErrors.Forbidden;
        if (await sales.FindAsync(command.Id, cancellationToken) is not { } sale) return FinanceErrors.SaleNotFound;

        return await operation.KeepAsync(
            token => sales.RemoveAsync(sale.Id, token),
            lines => lines.In(null, FinanceAuditActions.SaleRemoved, FinanceAuditActions.Subject, sale.Id), cancellationToken);
    }
}
