namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What tells one company of the market from another: its name in its city, in capitals, so that how it was typed makes no difference.</summary>
public sealed record MarketCompanyName
{
    private MarketCompanyName(string name, int cityCode) => (Name, CityCode) = (name, cityCode);

    public string Name { get; }

    public int CityCode { get; }

    public static MarketCompanyName Of(MarketCompany company) => Of(company.Name, company.CityCode);

    public static MarketCompanyName Of(string name, int cityCode) => new(name.ToUpperInvariant(), cityCode);
}
