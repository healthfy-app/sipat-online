using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The buyer's page reads the order while it waits for the payment, and later from the link in the e-mail.</summary>
public sealed class GetSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, IUseCase<SettlePaymentCommand, bool> settle)
    : IUseCase<GetSiteOrderQuery, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(GetSiteOrderQuery query, CancellationToken cancellationToken)
    {
        if (tickets.Read(query.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);

        if (query.Check && order is { Status: SiteOrderStatus.Pending, Charge: { } charge })
        {
            var settled = await settle.HandleAsync(new SettlePaymentCommand(charge.Id), cancellationToken);
            if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
            order = await orders.FindAsync(id, cancellationToken) ?? order;
        }

        return Result<SiteOrderView>.Success(new SiteOrderView(query.Ticket!, order));
    }
}
