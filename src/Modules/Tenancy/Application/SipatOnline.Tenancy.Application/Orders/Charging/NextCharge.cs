using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Application.Orders.Charging;

/// <summary>
/// Makes the next charge of an order and keeps it. A boleto is issued in the name of the CNPJ that was typed, so there is a
/// ceiling for them; and it leaves by e-mail too, because who pays it is often not who buys. The e-mail is asked again for
/// each boleto: the line of the one before is not worth paying any more. A renewal's first boleto also asks the operation to let it in.
/// </summary>
public sealed class NextCharge(IPaymentGateway gateway, LastCharge last, IBoletoCeiling ceiling, ISiteMailOutbox mails)
{
    public async Task<Result<SiteOrderView>> MakeAsync(string ticket, SiteOrder order, PaymentMethod method, string? address, CancellationToken cancellationToken)
    {
        if (method == PaymentMethod.Boleto && Refusal(order, address) is { } refusal) return Result<SiteOrderView>.Failure(refusal);
        PaymentCharge charge;
        try
        {
            charge = await gateway.ChargeAsync(order with { Method = method }, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            if (method == PaymentMethod.Boleto) await last.ClearIfMovedAsync(order);
            return Result<SiteOrderView>.Failure(SiteOrderErrors.GatewayDown);
        }

        var kept = await last.KeepAsync(order, method, charge);
        if (method == PaymentMethod.Boleto && kept.Charge?.Id == charge.Id)
        {
            await mails.AgainAsync(SiteMailKind.BoletoIssued, order.Id, TimeSpan.Zero, CancellationToken.None);
            // a renewal has its company already: its boleto is what puts it at the door, and the operation hears it now
            if (kept is { IsRenewal: true, Entry: EntryStatus.Waiting })
                await mails.AddAsync(SiteMailKind.EntryRequested, order.Id, TimeSpan.Zero, CancellationToken.None);
        }

        return Result<SiteOrderView>.Success(new SiteOrderView(ticket, kept));
    }

    private DomainError? Refusal(SiteOrder order, string? address)
    {
        if (!order.Buyer.Cnpj.All(char.IsAsciiDigit)) return BoletoErrors.NumbersOnly;
        return ceiling.TryTake(address) ? null : BoletoErrors.Crowded;
    }
}
