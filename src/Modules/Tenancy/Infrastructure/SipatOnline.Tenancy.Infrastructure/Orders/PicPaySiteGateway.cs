using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The gateway the site charges with: two products of PicPay, each with its own account. The Pix and the card go to one and
/// the boletos to the other, by the way an order is paid or by the id of the charge. Either works without the other.
/// </summary>
public sealed class PicPaySiteGateway(PicPayPaymentGateway checkout, PicPayBoletos boletos) : IPaymentGateway
{
    public async Task<PaymentsState> StateAsync(CancellationToken cancellationToken) =>
        await checkout.StateAsync(cancellationToken) with { Boleto = await boletos.IsOnAsync(cancellationToken) };

    public Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken) =>
        order.Method == PaymentMethod.Boleto ? boletos.IssueAsync(order, cancellationToken) : checkout.ChargeAsync(order, cancellationToken);

    public PaymentCharge? NextCardCharge(SiteOrder order) => checkout.NextCardCharge(order);

    public Task<CardAnswer> ChargeCardAsync(SiteOrder order, CardPayment card, CancellationToken cancellationToken) =>
        checkout.ChargeCardAsync(order, card, cancellationToken);

    public Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken) =>
        IsBoleto(chargeId) ? boletos.FindAsync(chargeId, cancellationToken) : checkout.FindAsync(chargeId, cancellationToken);

    public Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        IsBoleto(chargeId) ? boletos.CancelAsync(chargeId, cancellationToken) : checkout.CancelAsync(chargeId, cancellationToken);

    public Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken) => checkout.IsAuthenticAsync(token, cancellationToken);

    public Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) => checkout.AcceptsAsync(account, cancellationToken);

    private static bool IsBoleto(string chargeId) => PicPayChargeId.BoletoOf(chargeId) is not null;
}
