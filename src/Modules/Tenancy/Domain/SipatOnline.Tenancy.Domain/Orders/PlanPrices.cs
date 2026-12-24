using SipatOnline.BuildingBlocks.Domain.Plans;

namespace SipatOnline.Tenancy.Domain.Orders;

/// <summary>
/// The price of each plan for each bracket of people, in whole reais, for one SIPAT with 30 days of access. The site shows
/// the same table (src/Site/src/plans.ts) and a test keeps the two equal; what is charged is always this one.
/// </summary>
public static class PlanPrices
{
    private static readonly int[] Tops = [50, 100, 150, 200, 250, 300, 350, 400, 450, 500, 600, 700, 800, 900, 1000, 1500, 2000];

    /// <summary>A row for each plan, smallest plan first, and in it a price for each bracket.</summary>
    private static readonly decimal[][] Values =
    [
        [512, 815, 1070, 1298, 1508, 1704, 1890, 2068, 2237, 2400, 2712, 3010, 3288, 3564, 3820, 5010, 6080],
        [671, 1050, 1364, 1642, 1898, 2133, 2359, 2568, 2772, 2970, 3336, 3689, 4024, 4338, 4640, 6030, 7260],
        [711, 1125, 1472, 1780, 2063, 2328, 2580, 2816, 3047, 3265, 3684, 4081, 4456, 4815, 5170, 6765, 8180],
        [871, 1360, 1766, 2124, 2453, 2760, 3045, 3320, 3582, 3835, 4308, 4760, 5184, 5598, 5990, 7770, 9360],
    ];

    /// <summary>
    /// What a partner (a reseller) pays for a company of its own: the table the site had until 18/12/2026, the owners' "Preço
    /// Revenda". The difference to the table above is the partner's margin. The site has no copy: whoever reads its code would see
    /// it, so it goes only with the checkout of a partner's purchase (<see cref="Resale"/>).
    /// </summary>
    private static readonly decimal[][] ResaleValues =
    [
        [325, 650, 837, 1002, 1153, 1293, 1421, 1548, 1665, 1780, 1992, 2191, 2384, 2565, 2740, 3540, 4220],
        [350, 700, 909, 1096, 1265, 1422, 1572, 1712, 1850, 1980, 2226, 2457, 2680, 2889, 3100, 4020, 4840],
        [375, 750, 981, 1186, 1375, 1551, 1719, 1880, 2030, 2175, 2454, 2723, 2968, 3213, 3450, 4500, 5460],
        [400, 800, 1052, 1278, 1485, 1680, 1866, 2040, 2210, 2375, 2682, 2982, 3264, 3528, 3790, 4980, 6060],
    ];

    public static IReadOnlyList<int> Brackets => Tops;

    /// <summary>The partner's table, as its checkout reads it: for each plan, the price of each bracket.</summary>
    public static IReadOnlyDictionary<string, IReadOnlyDictionary<int, decimal>> Resale { get; } = Enum.GetValues<CompanyPlan>().ToDictionary(
        plan => plan.ToString(),
        plan => (IReadOnlyDictionary<int, decimal>)Tops.Select((top, index) => (top, value: ResaleValues[(int)plan][index]))
            .ToDictionary(row => row.top, row => row.value));

    /// <summary>The bracket a number of people falls in and its price, or null where the price is a proposal.</summary>
    public static (int Top, decimal Value)? Of(CompanyPlan plan, int people, bool resale = false)
    {
        if (people < 1) return null;
        var index = Array.FindIndex(Tops, top => people <= top);
        return index < 0 ? null : (Tops[index], (resale ? ResaleValues : Values)[(int)plan][index]);
    }
}
