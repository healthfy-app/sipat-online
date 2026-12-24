using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A charge as Asaas answers it, in the fields the site reads. The external reference is the order's id.</summary>
internal sealed record AsaasPayment(string? Id, string? Status, string? BillingType, decimal Value, string? InvoiceUrl, string? BankSlipUrl,
    string? ExternalReference, DateOnly? DueDate, bool Deleted)
{
    public const string Pix = "PIX";
    public const string Boleto = "BOLETO";
    public const string Card = "CREDIT_CARD";

    public Guid? OrderId => Guid.TryParseExact(ExternalReference, "D", out var id) ? id : null;

    /// <summary>Whether somebody could still pay it. One past its day still can: Asaas only calls it late.</summary>
    public bool IsOpen => !Deleted && Status is "PENDING" or "OVERDUE";

    public PaymentMethod Method => BillingType switch
    {
        Pix => PaymentMethod.Pix,
        Boleto => PaymentMethod.Boleto,
        _ => PaymentMethod.Card,
    };

    /// <summary>
    /// CONFIRMED is enough for a card, whose money only arrives a month later, and for a boleto; a Pix may stay there while a
    /// precautionary hold is looked at, so it only counts once RECEIVED. A dispute of the card is money on its way back, until
    /// it is won: the sale stands, and only the bank still has to pass the money on.
    /// </summary>
    public PaymentState State => Status switch
    {
        "RECEIVED" or "RECEIVED_IN_CASH" or "DUNNING_RECEIVED" or "AWAITING_CHARGEBACK_REVERSAL" => PaymentState.Paid,
        "CONFIRMED" when BillingType != Pix => PaymentState.Paid,
        "REFUNDED" or "REFUND_REQUESTED" or "REFUND_IN_PROGRESS" => PaymentState.Returned,
        "CHARGEBACK_REQUESTED" or "CHARGEBACK_DISPUTE" => PaymentState.Returned,
        _ when Deleted => PaymentState.Ended,
        "AWAITING_RISK_ANALYSIS" => PaymentState.Checking,
        _ => PaymentState.Waiting,
    };

    public static string TypeOf(PaymentMethod method) => method switch
    {
        PaymentMethod.Pix => Pix,
        PaymentMethod.Boleto => Boleto,
        _ => Card,
    };
}
