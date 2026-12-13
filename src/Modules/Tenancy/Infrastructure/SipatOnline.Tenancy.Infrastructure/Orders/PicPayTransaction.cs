namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The payment inside a charge; a Pix has one, and so has a card.</summary>
internal sealed record PicPayTransaction(string? TransactionStatus, PicPayPix? Pix, PicPayCardAnswer? Credit = null);
