using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>The buyer's page reads the order while it waits for the payment, and later from the link in the e-mail.</summary>
public sealed class GetSiteOrder(ISiteOrderStore orders, ISiteOrderTickets tickets, LastCharge last)
    : IUseCase<GetSiteOrderQuery, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(GetSiteOrderQuery query, CancellationToken cancellationToken)
    {
        if (tickets.Read(query.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } order)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);

        if (query.Check && order.Status == SiteOrderStatus.Pending)
        {
            var settled = await last.SettleAsync(order, cancellationToken);
            if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
            order = settled.Value;
        }

        return Result<SiteOrderView>.Success(new SiteOrderView(query.Ticket!, order));
    }
}
