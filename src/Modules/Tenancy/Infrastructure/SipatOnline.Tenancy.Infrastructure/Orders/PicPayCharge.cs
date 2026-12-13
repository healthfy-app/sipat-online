using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A charge as PicPay answers it, in the fields the site reads; the amounts are in cents.</summary>
internal sealed record PicPayCharge(string? ChargeStatus, int? Amount, int? OriginalAmount, int? RefundedAmount, IReadOnlyList<PicPayTransaction>? Transactions)
{
    /// <summary>What was charged, before anything given back.</summary>
    public int Whole => OriginalAmount is > 0 and var whole ? whole : Amount ?? 0;

    public bool IsPix => Transactions is [{ Pix: not null }, ..];

    /// <summary>The charge and its payment read together. A Pix given back may go on as PAID: the money returned tells.</summary>
    public PaymentState State
    {
        get
        {
            var payment = Transactions is [{ TransactionStatus: var status }, ..] ? status : null;
            if (ChargeStatus == "REFUNDED" || payment is "REFUNDED" or "CHARGEBACK" || (RefundedAmount > 0 && RefundedAmount >= Whole))
                return PaymentState.Returned;
            if (ChargeStatus == "PAID") return PaymentState.Paid;
            return ChargeStatus is "CANCELED" or "DENIED" or "ERROR" || payment is "CANCELED" or "EXPIRED" or "DENIED" or "ERROR"
                ? PaymentState.Ended
                : PaymentState.Waiting;
        }
    }
}
