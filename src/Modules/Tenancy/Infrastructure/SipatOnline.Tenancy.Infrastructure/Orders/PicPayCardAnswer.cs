namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>Why the bank refused a card: the code and the words of the banks' own table (Abecs 021). Nothing else of the card is read.</summary>
internal sealed record PicPayCardAnswer(string? ReasonCode, string? ReasonMessage);
