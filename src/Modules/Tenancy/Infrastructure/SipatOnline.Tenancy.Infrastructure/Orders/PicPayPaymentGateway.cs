using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// PicPay charges for the site, by Pix. Not by card: its page takes no reference of ours and its answer brings none, so a card
/// paid there could not be tied to its order. PicPay has no boleto in this product.
/// </summary>
public sealed class PicPayPaymentGateway(IPaymentAccountStore accounts, PicPayClient picpay, IOptions<PicPayOptions> options) : IPaymentGateway
{
    private const decimal Cents = 100m;

    private static readonly PaymentMethod[] Offered = [PaymentMethod.Pix];

    public IReadOnlyList<PaymentMethod> Methods => Offered;

    public async Task<PaymentsState> StateAsync(CancellationToken cancellationToken)
    {
        var account = await accounts.FindAsync(cancellationToken);
        return new PaymentsState(account is not null, account is { IsTest: true });
    }

    public async Task<PaymentCharge> ChargeAsync(SiteOrder order, CancellationToken cancellationToken)
    {
        var account = await AccountAsync(cancellationToken);
        var id = PicPayChargeId.Next(order);
        var body = new PicPayPixCharge("GATEWAY", id, PicPayCustomer.Of(order.Buyer),
            [new PicPayPixTransaction(decimal.ToInt32(order.Value * Cents), new PicPayPixTerm((int)options.Value.PixLifetime.TotalSeconds))]);
        PicPayCharge? charge;
        try
        {
            charge = await picpay.SendAsync<PicPayCharge>(account, HttpMethod.Post, "charge/pix", body, cancellationToken);
        }
        catch (PaymentGatewayException)
        {
            // an answer that was lost, or a click that came first: the charge may be there, and a second one must not be made
            charge = await ReadAsync(account, id, cancellationToken);
            if (charge is null) throw;
        }

        return charge?.Transactions is [{ Pix.QrCode: { Length: > 0 } code }, ..]
            ? new PaymentCharge(id, null, null, code)
            : throw new PaymentGatewayException("PicPay answered without the Pix code.");
    }

    public async Task<GatewayPayment?> FindAsync(string chargeId, CancellationToken cancellationToken)
    {
        // a notice of something else the account sells is not asked about
        if (PicPayChargeId.OrderOf(chargeId) is not { } order || await accounts.FindAsync(cancellationToken) is not { } account) return null;
        return await ReadAsync(account, chargeId, cancellationToken) is { } charge
            ? new GatewayPayment(chargeId, order, Whole(charge) / Cents, State(charge))
            : null;
    }

    public async Task CancelAsync(string chargeId, CancellationToken cancellationToken) =>
        await picpay.SendAsync<PicPayCharge>(await AccountAsync(cancellationToken), HttpMethod.Post, $"charge/{chargeId}/refund", null, cancellationToken);

    public async Task<bool> IsAuthenticAsync(string? token, CancellationToken cancellationToken) =>
        !string.IsNullOrEmpty(token) && await accounts.FindAsync(cancellationToken) is { } account &&
        CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(token), Encoding.UTF8.GetBytes(account.NoticeToken));

    public Task<bool> AcceptsAsync(PaymentAccount account, CancellationToken cancellationToken) => picpay.AcceptsAsync(account, cancellationToken);

    /// <summary>The charge and its payment read together. A Pix given back may go on as PAID: the money returned tells.</summary>
    private static PaymentState State(PicPayCharge charge)
    {
        var payment = charge.Transactions is [{ TransactionStatus: var status }, ..] ? status : null;
        if (charge.ChargeStatus == "REFUNDED" || payment is "REFUNDED" or "CHARGEBACK" || (charge.RefundedAmount > 0 && charge.RefundedAmount >= Whole(charge)))
            return PaymentState.Returned;
        if (charge.ChargeStatus == "PAID") return PaymentState.Paid;
        return charge.ChargeStatus is "CANCELED" or "DENIED" or "ERROR" || payment is "CANCELED" or "EXPIRED" or "DENIED" or "ERROR"
            ? PaymentState.Ended
            : PaymentState.Waiting;
    }

    /// <summary>What was charged, before anything given back.</summary>
    private static int Whole(PicPayCharge charge) => charge.OriginalAmount > 0 ? charge.OriginalAmount : charge.Amount;

    private Task<PicPayCharge?> ReadAsync(PaymentAccount account, string chargeId, CancellationToken cancellationToken) =>
        picpay.SendAsync<PicPayCharge>(account, HttpMethod.Get, $"charge/{chargeId}", null, cancellationToken);

    private async Task<PaymentAccount> AccountAsync(CancellationToken cancellationToken) =>
        await accounts.FindAsync(cancellationToken) ?? throw new PaymentGatewayException("There is no payment account.");
}
