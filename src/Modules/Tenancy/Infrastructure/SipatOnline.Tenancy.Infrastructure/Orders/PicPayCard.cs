namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The card, as the token PicPay itself gave to the buyer's browser: it pays one charge, within five minutes. The months are
/// the seller's (MERCHANT, without interest for the buyer), or none.
/// </summary>
internal sealed record PicPayCard(string TemporaryCardToken, int InstallmentNumber, string InstallmentType);
