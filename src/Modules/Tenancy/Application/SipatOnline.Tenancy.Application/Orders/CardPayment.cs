namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A card as it reaches the server: never its number. The buyer's browser hands the card to the gateway and brings back a
/// token that pays one charge within minutes, the whole price at once. With it comes the address the request came from,
/// which the gateway's fraud check asks for.
/// </summary>
public sealed record CardPayment(string Token, string? Address)
{
    private const int LongestToken = 200;

    /// <summary>What the page sent, or null when it is not a token of the gateway.</summary>
    public static CardPayment? Of(string? token, string? address) =>
        token is { Length: > 0 and <= LongestToken } && token.All(IsOfAToken) ? new CardPayment(token, address) : null;

    /// <summary>Without the token and the address: a record writes every field, and this one may end up in a log.</summary>
    public override string ToString() => nameof(CardPayment);

    /// <summary>The alphabet of the gateway's tokens, as card_t/AIChh82EgN440hTW8vQq.</summary>
    private static bool IsOfAToken(char character) => char.IsAsciiLetterOrDigit(character) || character is '.' or '/' or '_' or '+' or '-';
}
