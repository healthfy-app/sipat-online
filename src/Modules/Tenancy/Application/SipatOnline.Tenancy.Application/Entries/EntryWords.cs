namespace SipatOnline.Tenancy.Application.Entries;

/// <summary>What the history says of an order joined to the company of its customer.</summary>
public static class EntryWords
{
    /// <summary>The company the order had opened, the one that took its place and the order.</summary>
    /// <param name="stayed">What <see cref="StayedOn"/> says, when the company was not turned off.</param>
    public static string Joined(string madeKey, string companyKey, string order, string stayed) => $"{madeKey}→{companyKey} · pedido {order}{stayed}";

    public static string StayedOn(string code) => $" · não foi desligada ({code})";
}
