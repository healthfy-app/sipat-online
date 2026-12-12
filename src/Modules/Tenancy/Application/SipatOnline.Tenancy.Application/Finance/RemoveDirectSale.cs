using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>The operation takes away a sale it wrote down by mistake. The record of who did it stays.</summary>
public sealed class RemoveDirectSale(ICurrentActor actor, ITenantContext tenantContext, IDirectSaleStore sales, IAuditTrail audit,
    TimeProvider clock) : IUseCase<RemoveDirectSaleCommand, bool>
{
    public async Task<Result<bool>> HandleAsync(RemoveDirectSaleCommand command, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return Result<bool>.Failure(FinanceErrors.Forbidden);
        if (await sales.FindAsync(command.Id, cancellationToken) is not { } sale) return Result<bool>.Failure(FinanceErrors.SaleNotFound);

        await audit.WriteSaleChangeAsync(actor, sale.Id, "finance.sale.removed", clock, cancellationToken);
        await sales.RemoveAsync(sale.Id, cancellationToken);
        return Result<bool>.Success(true);
    }
}
