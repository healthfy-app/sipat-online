using System.Globalization;
using System.Text.RegularExpressions;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;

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

    /// <summary>A partner sees its margin from the site's resale table and pays the server's: the two are one table.</summary>
    [Fact]
    public void The_site_and_the_server_have_the_same_resale_prices()
    {
        var source = File.ReadAllText(Path.Combine(Path.GetDirectoryName(SitePlans())!, "resale.ts"));
        var table = source[source.IndexOf("export const resalePrices", StringComparison.Ordinal)..];
        foreach (var plan in Enum.GetValues<CompanyPlan>())
        {
            var block = Regex.Match(table, $@"{plan}: \{{(?<rows>[^}}]*)\}}").Groups["rows"].Value;
            var shown = Regex.Matches(block, @"(\d+): (\d+)")
                .ToDictionary(match => Number(match.Groups[1].Value), match => (decimal)Number(match.Groups[2].Value));

            Assert.Equal(PlanPrices.Brackets, shown.Keys);
            Assert.All(shown, row => Assert.Equal((row.Key, row.Value), PlanPrices.Of(plan, row.Key, resale: true)));
            // the partner never pays more than its customer would on the site
            Assert.All(shown, row => Assert.True(row.Value < PlanPrices.Of(plan, row.Key)!.Value.Value));
        }
    }

    /// <summary>The quote by e-mail is drawn by the server and the one to download by the site: both say the same of each plan.</summary>
    [Fact]
    public void The_site_and_the_server_say_the_same_of_each_plan()
    {
        var source = File.ReadAllText(SitePlans());
        var plans = source[source.IndexOf("export const plans:", StringComparison.Ordinal)..source.IndexOf("export const metal", StringComparison.Ordinal)]
            .Split("name: '", StringSplitOptions.None)[1..];

        Assert.Equal(plans.Select(plan => plan[..plan.IndexOf('\'', StringComparison.Ordinal)]), PlanOffers.All.Select(offer => offer.Plan.ToString()));
        Assert.Equal(plans.Select(plan => Regex.Match(plan, "pitch: '([^']*)'").Groups[1].Value), PlanOffers.All.Select(offer => offer.Pitch));
        Assert.Equal(plans.Select(plan => Regex.Matches(plan, "text: '([^']*)'").Select(match => match.Groups[1].Value)), PlanOffers.All.Select(offer => offer.Features));
    }

    [Theory]
    [InlineData(1186, "mil cento e oitenta e seis reais")]
    [InlineData(6060, "seis mil e sessenta reais")]
    [InlineData(2500, "dois mil e quinhentos reais")]
    [InlineData(100, "cem reais")]
    [InlineData(1, "um real")]
    public void The_total_is_also_in_words(int value, string words) => Assert.Equal(words, MoneyInWords.Of(value));

    [Fact]
    public void Only_a_quote_at_our_own_price_goes_out_on_our_letterhead()
    {
        Assert.True(QuoteRequestRules.IsOurs(CompanyPlan.Ouro, 200, 1780m, "20261214-OURO-200-K7M"));
        Assert.False(QuoteRequestRules.IsOurs(CompanyPlan.Ouro, 200, 10m, "20261214-OURO-200-K7M"));
        Assert.False(QuoteRequestRules.IsOurs(CompanyPlan.Ouro, 180, 1780m, "20261214-OURO-200-K7M"));
        Assert.False(QuoteRequestRules.IsOurs(CompanyPlan.Ouro, 200, 1780m, "ligue para 0800"));
    }

    [Fact]
    public void A_number_of_people_pays_the_bracket_above_it()
    {
        Assert.Equal((50, 512m), PlanPrices.Of(CompanyPlan.Bronze, 1));
        Assert.Equal((100, 815m), PlanPrices.Of(CompanyPlan.Bronze, 51));
        Assert.Equal((2000, 9360m), PlanPrices.Of(CompanyPlan.Diamante, 2000));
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
