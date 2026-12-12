namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>A Pix as PicPay takes it. The id is ours: PicPay refuses a second charge with it, and the charge is read by it.</summary>
internal sealed record PicPayPixCharge(
    string PaymentSource, string MerchantChargeId, PicPayCustomer? Customer, IReadOnlyList<PicPayPixTransaction> Transactions);
