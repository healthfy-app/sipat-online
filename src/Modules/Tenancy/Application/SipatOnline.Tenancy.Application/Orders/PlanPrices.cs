namespace SipatOnline.Tenancy.Application.Orders;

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

    public static IReadOnlyList<int> Brackets => Tops;

    /// <summary>The bracket a number of people falls in and its price, or null where the price is a proposal.</summary>
    public static (int Top, decimal Value)? Of(CompanyPlan plan, int people)
    {
        if (people < 1) return null;
        var index = Array.FindIndex(Tops, top => people <= top);
        return index < 0 ? null : (Tops[index], Values[(int)plan][index]);
    }
}
