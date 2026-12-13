using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What a company of the market may carry. The database keeps the same lengths.</summary>
public static class MarketCompanyRules
{
    public const int NameLength = 200;
    public const int ContactLength = 200;
    public const int SourceLength = 500;
    public const int SourceUrlLength = 500;
    public const int NoteLength = 500;

    /// <summary>How many the map reads: more than the operation writes by hand.</summary>
    public const int Listed = 5_000;

    // an IBGE city code has seven digits and starts with its state's two: 11 (Rondônia) to 53 (Distrito Federal)
    public const int FirstCityCode = CityCodes.First;
    public const int LastCityCode = CityCodes.Last;

    public static string? Optional(string? text) => string.IsNullOrWhiteSpace(text) ? null : text.Trim();

    /// <summary>A reference's address opens in the browser, so it is an http or https one and nothing else.</summary>
    public static bool IsWebAddress(string text) =>
        Uri.TryCreate(text, UriKind.Absolute, out var address) && (address.Scheme == Uri.UriSchemeHttp || address.Scheme == Uri.UriSchemeHttps);
}
