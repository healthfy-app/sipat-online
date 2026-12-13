namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>How much, in cents, what the statement of the card will show, and the card.</summary>
internal sealed record PicPayCardTransaction(string PaymentType, int Amount, string SoftDescriptor, PicPayCard Credit);
