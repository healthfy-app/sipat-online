using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A paid order becomes a company. The order is taken first, inside the transaction: of two clicks only one creates, and a
/// refusal (an address taken, a short password) gives the order back as it was.
/// </summary>
public sealed class ActivateSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IApplicationUnitOfWork unitOfWork, SiteCompanyOpener opener)
    : IUseCase<ActivateSiteOrderCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ActivateSiteOrderCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        if (order.Status == SiteOrderStatus.Pending) return Result<SiteOrderView>.Failure(SiteOrderErrors.NotPaid);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await orders.MarkActiveAsync(id, cancellationToken)) return Result<SiteOrderView>.Failure(SiteOrderErrors.AlreadyUsed);

        var key = string.IsNullOrWhiteSpace(command.Key) ? order.Buyer.Key : command.Key;
        var opened = await opener.OpenAsync(order with { Buyer = order.Buyer with { Key = key } }, command.Password, cancellationToken);
        if (!opened.IsSuccess) return Result<SiteOrderView>.Failure(opened.Error);

        await orders.SetCompanyAsync(id, opened.Value.Id.Value, opened.Value.Key.Value, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order with
        {
            Status = SiteOrderStatus.Active,
            CompanyId = opened.Value.Id.Value,
            Buyer = order.Buyer with { Key = opened.Value.Key.Value },
        }));
    }
}
