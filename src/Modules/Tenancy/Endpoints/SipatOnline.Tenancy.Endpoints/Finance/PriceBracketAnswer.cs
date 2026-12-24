using SipatOnline.Tenancy.Application.Finance;

namespace SipatOnline.Tenancy.Endpoints.Finance;

/// <summary>A bracket of the site's prices, with what each plan asks for it.</summary>
internal sealed record PriceBracketAnswer(int Top, IReadOnlyDictionary<string, decimal> Values)
{
    public static PriceBracketAnswer Of(PriceBracket bracket) =>
        new(bracket.Top, bracket.Values.ToDictionary(price => price.Key.ToString(), price => price.Value));
}
