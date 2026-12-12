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
        [325, 650, 837, 1002, 1153, 1293, 1421, 1548, 1665, 1780, 1992, 2191, 2384, 2565, 2740, 3540, 4220],
        [350, 700, 909, 1096, 1265, 1422, 1572, 1712, 1850, 1980, 2226, 2457, 2680, 2889, 3100, 4020, 4840],
        [375, 750, 981, 1186, 1375, 1551, 1719, 1880, 2030, 2175, 2454, 2723, 2968, 3213, 3450, 4500, 5460],
        [400, 800, 1052, 1278, 1485, 1680, 1866, 2040, 2210, 2375, 2682, 2982, 3264, 3528, 3790, 4980, 6060],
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
