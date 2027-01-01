using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Application.UnitTests.Tenancy.Finance;

/// <summary>Each number of the finance opens what it adds up: the report has to carry all of it, whatever the year it is of.</summary>
public sealed class FinanceListsTests
{
    [Fact]
    public async Task What_a_company_owes_of_other_years_goes_with_it_and_no_number_of_the_year_counts_it()
    {
        var scene = FinanceScene.Operation();
        scene.Sold(FinanceScene.Aurora, "2025-03-01", 700m, 80);
        var late = scene.Sold(FinanceScene.Aurora, "2025-10-01", 300m, 20, received: false);
        var ahead = scene.Sold(FinanceScene.Aurora, "2027-02-01", 900m, 90, received: false);
        var sold = scene.Sold(FinanceScene.Aurora, "2026-12-05", 2_000m, 400);
        var gone = new DirectSale(Guid.NewGuid(), Guid.NewGuid(), "Extinta", 500m, 40, new DateOnly(2025, 8, 1), false, null, FinanceScene.Now);
        scene.Sales.Seed(gone);

        var report = await Read(scene, 2026);

        var aurora = report.Companies.Single(row => row.Id == FinanceScene.Aurora.Id);
        Assert.Equal([sold.Id], aurora.Sales.Select(sale => sale.Id));
        Assert.Equal([ahead.Id, late.Id], aurora.OtherYears.Select(sale => sale.Id));
        Assert.Equal((2_000m, 0m, 400), (aurora.Received, aurora.ToReceive, aurora.People));
        // nothing else of it is of this year, and it still has its line: what it owes is late
        var extinct = report.Companies.Single(row => row.Name == "Extinta");
        Assert.Equal((0, gone.Id), (extinct.Sales.Count, Assert.Single(extinct.OtherYears).Id));
        Assert.Equal((1, 800m, 2), (report.Totals.Companies, report.Totals.Overdue, report.Totals.OverdueSales));
    }

    [Theory]
    [InlineData(2025)]
    [InlineData(2026)]
    [InlineData(2027)]
    [InlineData(2028)]
    public async Task Every_number_is_the_sum_of_what_the_report_lists(int year)
    {
        var scene = FinanceScene.Operation();
        scene.Sold(FinanceScene.Aurora, "2025-10-01", 300m, 20, received: false);
        scene.Sold(FinanceScene.Aurora, "2026-12-05", 2_000m, 400);
        scene.Sold(FinanceScene.Boreal, "2026-11-20", 900.50m, 30, received: false);
        // it renews in 2028, after the months ahead
        scene.Sold(FinanceScene.Boreal, "2027-03-10", 1_000m, 50, received: false);

        var report = await Read(scene, year);

        var owed = report.Companies.SelectMany(row => row.Sales.Concat(row.OtherYears)).Where(sale => !sale.Received).ToList();
        var late = owed.Where(sale => sale.Day < report.Today).ToList();
        Assert.Equal((report.Totals.Overdue, report.Totals.OverdueSales), (late.Sum(sale => sale.Value), late.Count));
        Assert.Equal(report.Totals.Renewal, Expected(day => day.Year == year));
        var last = report.Forecast.Months[^1];
        Assert.Equal(report.Forecast.Months.Sum(month => month.ToReceive), owed.Where(sale => sale.Day < new DateOnly(last.Year, last.Month, 1).AddMonths(1)).Sum(sale => sale.Value));
        Assert.All(report.Forecast.Months, month => Assert.Equal(month.Renewal, Expected(day => (day.Year, day.Month) == (month.Year, month.Month))));

        RenewalAmount Expected(Func<DateOnly, bool> on)
        {
            var renewals = report.Forecast.Renewals.Where(renewal => on(renewal.Day)).ToList();
            return new RenewalAmount(renewals.Sum(renewal => renewal.Amount.SameValue), renewals.Sum(renewal => renewal.Amount.SitePrice));
        }
    }

    private static async Task<FinanceReport> Read(FinanceScene scene, int year) =>
        (await new GetFinanceReport(scene.Actor, scene.TenantContext, scene.Finance, scene.Clock).HandleAsync(new GetFinanceReportQuery(year), CancellationToken.None)).Value;
}
