namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// A card as PicPay takes it from a server that never saw it. The id is ours: PicPay refuses a second charge with it, and the
/// charge is read by it. The address is the site's, scheme and host; the device is the buyer's, for PicPay's fraud check.
/// </summary>
internal sealed record PicPayCardCharge(
    string PaymentSource, string MerchantChargeId, string BillingUrlAddress, PicPayCustomer Customer, PicPayDevice? DeviceInformation,
    IReadOnlyList<PicPayCardTransaction> Transactions);
