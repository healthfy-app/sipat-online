using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// Makes the next charge of an order that is paid with a code or with a slip, and keeps it. A boleto is issued in the name of
/// the CNPJ that was typed, so there is a ceiling for them; and it leaves by e-mail too, because who pays it is often not who
/// buys. The e-mail is asked again for each boleto: the line of the one before is not worth paying any more. A boleto that
/// never reached the order is taken back before a Pix takes its place.
/// </summary>
public sealed class NextCharge(IPaymentGateway gateway, LastCharge last, IBoletoCeiling ceiling, ISiteMailOutbox mails)
{
    public async Task<Result<SiteOrderView>> MakeAsync(string ticket, SiteOrder order, PaymentMethod method, string? address, CancellationToken cancellationToken)
    {
        if (method == PaymentMethod.Boleto && Refusal(order, address) is { } refusal) return Result<SiteOrderView>.Failure(refusal);
        if (method != PaymentMethod.Boleto && !await last.ClearAsync(order)) return Result<SiteOrderView>.Failure(BoletoErrors.Loose);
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
            await mails.AgainAsync(SiteMailKind.BoletoIssued, order.Id, TimeSpan.Zero, CancellationToken.None);
        return Result<SiteOrderView>.Success(new SiteOrderView(ticket, kept, last.AwaitsCard(kept)));
    }

    private DomainError? Refusal(SiteOrder order, string? address)
    {
        if (!order.Buyer.Cnpj.All(char.IsAsciiDigit)) return BoletoErrors.NumbersOnly;
        // a click that goes on waiting for the boleto of the one before issues nothing
        return last.IsAsked(order) || ceiling.TryTake(address) ? null : BoletoErrors.Crowded;
    }
}
