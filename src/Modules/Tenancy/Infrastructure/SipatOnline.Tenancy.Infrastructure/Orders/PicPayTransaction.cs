namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>The payment inside a charge; a Pix has one.</summary>
internal sealed record PicPayTransaction(string? TransactionStatus, PicPayPix? Pix);
