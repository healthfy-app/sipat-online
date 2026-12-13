namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>What PicPay says of a refusal, as the log may keep it.</summary>
internal static class PicPayWords
{
    private const int Longest = 200;

    /// <summary>PicPay's own words, without any that may repeat what it was sent: a document, a phone, an e-mail, the token of a card.</summary>
    public static string Told(string? message)
    {
        var told = string.Join(' ', (message ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries)
            .Select(word => word.Any(letter => char.IsDigit(letter) || letter is '@' or '_') ? "…" : word));
        return told.Length > Longest ? told[..Longest] : told;
    }
}
