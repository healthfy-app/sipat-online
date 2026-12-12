using System.Globalization;
using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

public sealed class PlanPricesTests
{
    /// <summary>The buyer sees the site's table and pays the server's: a price changed in one of them only fails here.</summary>
    [Fact]
    public void The_site_and_the_server_have_the_same_prices()
    {
        var source = File.ReadAllText(SitePlans());
        var table = source[source.IndexOf("export const prices", StringComparison.Ordinal)..];
        foreach (var plan in Enum.GetValues<CompanyPlan>())
        {
            var block = Regex.Match(table, $@"{plan}: \{{(?<rows>[^}}]*)\}}").Groups["rows"].Value;
            var shown = Regex.Matches(block, @"(\d+): (\d+)")
                .ToDictionary(match => Number(match.Groups[1].Value), match => (decimal)Number(match.Groups[2].Value));

            Assert.Equal(PlanPrices.Brackets, shown.Keys);
            Assert.All(shown, row => Assert.Equal((row.Key, row.Value), PlanPrices.Of(plan, row.Key)));
        }
    }

    [Fact]
    public void A_number_of_people_pays_the_bracket_above_it()
    {
        Assert.Equal((50, 325m), PlanPrices.Of(CompanyPlan.Bronze, 1));
        Assert.Equal((100, 650m), PlanPrices.Of(CompanyPlan.Bronze, 51));
        Assert.Equal((2000, 6060m), PlanPrices.Of(CompanyPlan.Diamante, 2000));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(2001)]
    public void Outside_the_brackets_there_is_no_price(int people) => Assert.Null(PlanPrices.Of(CompanyPlan.Ouro, people));

    private static int Number(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    private static string SitePlans()
    {
        for (var folder = new DirectoryInfo(AppContext.BaseDirectory); folder is not null; folder = folder.Parent)
        {
            if (File.Exists(Path.Combine(folder.FullName, "SipatOnline.slnx"))) return Path.Combine(folder.FullName, "src", "Site", "src", "plans.ts");
        }

        throw new FileNotFoundException("SipatOnline.slnx is in no folder above the tests.");
    }
}
