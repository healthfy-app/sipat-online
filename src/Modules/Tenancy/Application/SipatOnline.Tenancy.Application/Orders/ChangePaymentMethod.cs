using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Another way to pay the same order, or a new charge in the place of one that can no longer be paid. A charge paid in the
/// meantime settles the order instead; one that still could be paid is taken back once the new one exists, so a gateway that
/// fails halfway never leaves the buyer without a way to pay. While a card that was sent may yet be charged, nothing else is.
/// </summary>
public sealed class ChangePaymentMethod(ISiteOrderStore orders, ISiteOrderTickets tickets, IPaymentGateway gateway, LastCharge last)
    : IUseCase<ChangePaymentMethodCommand, SiteOrderView>
{
    public async Task<Result<SiteOrderView>> HandleAsync(ChangePaymentMethodCommand command, CancellationToken cancellationToken)
    {
        if (tickets.Read(command.Ticket) is not { } id || await orders.FindAsync(id, cancellationToken) is not { } found)
            return Result<SiteOrderView>.Failure(SiteOrderErrors.NotFound);
        if (!Enum.TryParse<PaymentMethod>(command.Method, true, out var method) || !gateway.Methods.Contains(method))
            return Result<SiteOrderView>.Failure(SiteOrderErrors.Invalid);

        var settled = await last.SettleAsync(found, cancellationToken);
        if (!settled.IsSuccess) return Result<SiteOrderView>.Failure(settled.Error);
        var order = settled.Value;
        if (order.Status != SiteOrderStatus.Pending) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        var standing = await last.StandingAsync(order, cancellationToken);
        if (!standing.IsSuccess) return Result<SiteOrderView>.Failure(standing.Error);
        if (standing.Value == ChargeStanding.Held) return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order, Confirming: true));
        if (standing.Value == ChargeStanding.Open && order.Method == method)
            return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order));

        PaymentCharge charge;
        try
        {
            charge = await gateway.ChargeAsync(order with { Method = method }, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            return Result<SiteOrderView>.Failure(SiteOrderErrors.GatewayDown);
        }

        // the charge is made: the order keeps it even if the buyer has left
        await orders.SetChargeAsync(id, method, charge, CancellationToken.None);
        if (standing.Value == ChargeStanding.Open) await last.TakeBackAsync(order.Charge!.Id, CancellationToken.None);
        return Result<SiteOrderView>.Success(new SiteOrderView(command.Ticket!, order with { Method = method, Charge = charge }));
    }
}
