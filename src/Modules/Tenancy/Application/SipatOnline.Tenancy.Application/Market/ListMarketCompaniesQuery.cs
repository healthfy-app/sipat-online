namespace SipatOnline.Tenancy.Application.Market;

/// <summary>
/// A page of the companies of the market: of one city, of one state (the two digits its cities' codes start with) or of
/// the whole country, only those whose name has what was typed and that the filter lets through.
/// </summary>
public sealed record ListMarketCompaniesQuery(int? State, int? CityCode, string? Search, int Skip, MarketFilter Filter, MarketOrder Order = MarketOrder.Name);
