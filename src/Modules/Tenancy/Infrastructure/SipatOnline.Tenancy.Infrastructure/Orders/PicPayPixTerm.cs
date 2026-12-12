namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>How long the Pix may be paid, in seconds.</summary>
internal sealed record PicPayPixTerm(int Expiration);
