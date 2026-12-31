namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>What the operation's screen says of all the quotes a search finds: how many they are, how many are of the last days, and how many people they are for.</summary>
public sealed record QuoteTotals(int All, int Recent, long People);
