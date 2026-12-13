namespace SipatOnline.Tenancy.Application.Market;

/// <summary>What tells one company of the market from another: its name in its city.</summary>
public sealed record MarketCompanyName(string Name, int CityCode);
