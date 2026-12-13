namespace SipatOnline.Tenancy.Application.Market;

/// <summary>The divisions of the CNAE 2.0, its first two digits, that make each sector.</summary>
public static class MarketSectors
{
    /// <summary>An activity code has seven digits, and the first two are its division.</summary>
    public const int ActivitiesOfDivision = 100_000;

    public static int[] Divisions(MarketSector sector) => sector switch
    {
        MarketSector.Food => [10, 11, 12],
        MarketSector.Clothing => [13, 14, 15],
        MarketSector.Wood => [16, 17, 31],
        MarketSector.Chemistry => [19, 20, 21, 22],
        MarketSector.Minerals => [23],
        MarketSector.Metal => [24, 25],
        MarketSector.Machines => [26, 27, 28, 29, 30],
        MarketSector.OtherIndustry => [18, 32, 33],
        MarketSector.Construction => [41, 42, 43],
        MarketSector.Transport => [49, 50, 51, 52, 53],
        MarketSector.Waste => [36, 37, 38, 39],
        _ => [],
    };
}
