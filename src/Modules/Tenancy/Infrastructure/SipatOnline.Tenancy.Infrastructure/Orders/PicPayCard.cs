namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The card, as the token PicPay itself gave to the buyer's browser: it pays one charge, within five minutes. PicPay asks in
/// how many months and at whose cost: the site charges the whole price at once, which is one month and nobody's (NONE).
/// </summary>
internal sealed record PicPayCard(string TemporaryCardToken, int InstallmentNumber = 1, string InstallmentType = "NONE");
