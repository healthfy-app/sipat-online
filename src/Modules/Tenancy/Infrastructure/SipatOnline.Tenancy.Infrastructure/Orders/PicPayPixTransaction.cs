namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>How much, in cents, and until when.</summary>
internal sealed record PicPayPixTransaction(int Amount, PicPayPixTerm Pix);
