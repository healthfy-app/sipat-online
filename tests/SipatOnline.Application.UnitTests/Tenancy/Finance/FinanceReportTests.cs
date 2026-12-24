using System.Text.Json;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Domain.Finance;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Finance;

public sealed class FinanceReportTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_reads_the_finance(bool operatorInsideTheCompany) =>
        Refused.With(await Read(FinanceScene.NotTheOperation(operatorInsideTheCompany), null), "finance.forbidden", ErrorKind.Forbidden);

    [Fact]
    public async Task The_year_adds_the_sales_by_hand_to_the_site_s_paid_orders_and_leaves_the_unpaid_out()
    {
        var report = (await Read(SalesOf2026(), null)).Value;

        Assert.Equal((2026, FinanceScene.Today), (report.Year, report.Today));
        Assert.Equal(new[] { 2027, 2026 }, report.Years);
        Assert.Equal(new FinanceTotals(Received: 2_650m, ToReceive: 900.50m, Overdue: 900.50m, OverdueSales: 1, Sales: 3, SiteSales: 1, Companies: 3,
            People: 530, PreviousReceived: 0m, Renewal: new RenewalAmount(0m, 0m)), report.Totals);
        Assert.Equal(12, report.Months.Count);
        Assert.Equal(new FinanceMonth(11, 1, 30, 0m, 900.50m, new RenewalAmount(0m, 0m)), report.Months[10]);
        Assert.Equal(new FinanceMonth(12, 2, 500, 2_650m, 0m, new RenewalAmount(0m, 0m)), report.Months[11]);
        Assert.All(report.Months.Take(10), month => Assert.Equal((0, 0m, 0m), (month.Sales, month.Received, month.ToReceive)));
    }

    [Fact]
    public async Task Each_company_shows_what_it_paid_its_people_and_what_the_site_s_table_asks_for_them()
    {
        var scene = SalesOf2026();
        var order = scene.Finance.Orders.Single(item => item.Status == SiteOrderStatus.Active);

        var rows = (await Read(scene, 2026)).Value.Companies;

        Assert.Equal(new[] { "Aurora", "Boreal", "Cedro" }, rows.Select(row => row.Name));
        Assert.Equal((FinanceScene.Aurora.Id, CompanyPlan.Prata, true, 400, 2_000m, 0m, 2_568m),
            (rows[0].Id, rows[0].Plan, rows[0].IsActive, rows[0].People, rows[0].Received, rows[0].ToReceive, rows[0].SitePrice));
        Assert.Equal((30, 0m, 900.50m, 711m), (rows[1].People, rows[1].Received, rows[1].ToReceive, rows[1].SitePrice));
        // paid at 02:00 UTC of the 10th, which is still the 9th in Brasília; the company is off and still shows what it paid
        Assert.Equal((false, 100, 650m, 815m), (rows[2].IsActive, rows[2].People, rows[2].Received, rows[2].SitePrice));
        var site = Assert.Single(rows[2].Sales);
        Assert.Equal((FinanceSaleOrigin.Site, new DateOnly(2026, 12, 9), true, order.Number), (site.Origin, site.Day, site.Received, site.Number));
        var direct = Assert.Single(rows[0].Sales);
        Assert.Equal((FinanceSaleOrigin.Direct, new DateOnly(2026, 12, 5), 2_000m, 400, (string?)null), (direct.Origin, direct.Day, direct.Value, direct.People, direct.Number));
    }

    [Fact]
    public async Task Each_sale_expects_a_renewal_a_year_later_at_the_same_value_or_at_the_site_s_price()
    {
        var report = (await Read(SalesOf2026(), 2027)).Value;

        // Cedro is off: nobody expects it to buy again
        Assert.Equal(new[]
        {
            new ExpectedRenewal(FinanceScene.Boreal.Id, "Boreal", new DateOnly(2027, 11, 20), 30, new RenewalAmount(900.50m, 711m)),
            new ExpectedRenewal(FinanceScene.Aurora.Id, "Aurora", new DateOnly(2027, 12, 5), 400, new RenewalAmount(2_000m, 2_568m)),
        }, report.Forecast.Renewals);
        Assert.Equal((0, 0m, 2_650m, new RenewalAmount(2_900.50m, 3_279m)),
            (report.Totals.Sales, report.Totals.Received, report.Totals.PreviousReceived, report.Totals.Renewal));
        Assert.Equal(new RenewalAmount(900.50m, 711m), report.Months[10].Renewal);
        Assert.Equal(new RenewalAmount(2_000m, 2_568m), report.Months[11].Renewal);
        Assert.Equal(0, report.Totals.Companies);
        Assert.Equal(3, report.Companies.Count);
    }

    [Fact]
    public async Task The_months_ahead_go_from_this_month_to_the_same_month_next_year_and_what_is_late_counts_now()
    {
        var months = (await Read(SalesOf2026(), null)).Value.Forecast.Months;

        Assert.Equal(13, months.Count);
        Assert.Equal(new ForecastMonth(2026, 12, 900.50m, new RenewalAmount(0m, 0m)), months[0]);
        Assert.Equal(new ForecastMonth(2027, 11, 0m, new RenewalAmount(900.50m, 711m)), months[11]);
        Assert.Equal(new ForecastMonth(2027, 12, 0m, new RenewalAmount(2_000m, 2_568m)), months[12]);
    }

    [Fact]
    public async Task A_sale_nine_months_after_another_renews_it_and_one_before_that_is_expected_too()
    {
        var scene = FinanceScene.Operation();
        scene.Sold(FinanceScene.Aurora, "2025-12-01", 1_000m, 100);
        scene.Sold(FinanceScene.Aurora, "2026-06-10", 300m, 20);
        scene.Sold(FinanceScene.Aurora, "2026-12-05", 1_200m, 120);
        // never renewed: its year ended in November, before the month we are in
        scene.Sold(FinanceScene.Boreal, "2025-11-10", 800m, 60);

        var renewals = (await Read(scene, null)).Value.Forecast.Renewals;

        Assert.Equal(new[]
        {
            new ExpectedRenewal(FinanceScene.Aurora.Id, "Aurora", new DateOnly(2027, 6, 10), 20, new RenewalAmount(300m, 671m)),
            new ExpectedRenewal(FinanceScene.Aurora.Id, "Aurora", new DateOnly(2027, 12, 5), 120, new RenewalAmount(1_200m, 1_364m)),
        }, renewals);
    }

    [Fact]
    public async Task Two_payments_for_the_same_people_count_them_once_and_what_is_not_due_yet_is_not_late()
    {
        var scene = FinanceScene.Operation();
        scene.Sold(FinanceScene.Aurora, "2026-12-01", 1_000m, 400);
        scene.Sold(FinanceScene.Aurora, "2026-12-20", 1_000m, 400, received: false);

        var report = (await Read(scene, null)).Value;

        Assert.Equal((400, 1_000m, 1_000m), (report.Companies[0].People, report.Companies[0].Received, report.Companies[0].ToReceive));
        Assert.Equal((400, 1, 0m, 0), (report.Totals.People, report.Totals.Companies, report.Totals.Overdue, report.Totals.OverdueSales));
        Assert.Equal(1_000m, report.Forecast.Months[0].ToReceive);
    }

    [Fact]
    public async Task A_sale_whose_company_is_gone_and_a_paid_order_without_a_portal_stand_under_their_names()
    {
        var scene = FinanceScene.Operation();
        scene.Sales.Seed(new DirectSale(Guid.NewGuid(), Guid.NewGuid(), "Extinta", 500m, 40, new DateOnly(2026, 10, 3), true, null, FinanceScene.Now));
        scene.Ordered(null, "Nova Compradora", FinanceScene.Now, 700m, 100, SiteOrderStatus.Paid);

        var report = (await Read(scene, null)).Value;

        var gone = report.Companies.Where(row => row.Id is null).ToList();
        Assert.Equal(new[] { "Nova Compradora", "Extinta" }, gone.Select(row => row.Name));
        Assert.All(gone, row => Assert.Equal((null, false, null), ((CompanyPlan?)row.Plan, row.IsActive, row.SitePrice)));
        Assert.Equal((1_200m, 2, 5), (report.Totals.Received, report.Totals.Companies, report.Companies.Count));
        Assert.Empty(report.Forecast.Renewals);
    }

    [Fact]
    public async Task A_demonstration_company_and_its_sales_stay_out_of_everything()
    {
        var scene = SalesOf2026();
        var before = (await Read(scene, null)).Value;
        var demo = new FinanceCompany(Guid.NewGuid(), "Vitrine", CompanyPlan.Ouro, IsActive: true, IsDemo: true);
        scene.Finance.Companies.Add(demo);
        scene.Sold(demo, "2026-12-01", 9_000m, 900);
        scene.Sold(demo, "2025-12-20", 8_000m, 800);
        scene.Sold(demo, "2026-11-01", 7_000m, 700, received: false);
        scene.Ordered(demo, demo.Name, FinanceScene.Now, 6_000m, 600, SiteOrderStatus.Active);

        var report = (await Read(scene, null)).Value;

        Assert.Equal(before.Companies.Select(row => row.Name), report.Companies.Select(row => row.Name));
        Assert.Equal(before.Totals, report.Totals);
        Assert.Equal(before.Years, report.Years);
        Assert.Equal(before.Months, report.Months);
        Assert.Equal(before.Forecast.Months, report.Forecast.Months);
        Assert.Equal(before.Forecast.Renewals, report.Forecast.Renewals);
    }

    [Theory]
    [InlineData(1999)]
    [InlineData(2032)]
    public async Task A_year_out_of_reach_is_the_year_we_are_in(int year) =>
        Assert.Equal(2026, (await Read(SalesOf2026(), year)).Value.Year);

    [Fact]
    public async Task The_site_s_table_comes_along_a_row_for_each_bracket()
    {
        var prices = (await Read(FinanceScene.Operation(), null)).Value.Prices;

        Assert.Equal(PlanPrices.Brackets, prices.Select(bracket => bracket.Top));
        Assert.All(prices, bracket => Assert.Equal(Enum.GetValues<CompanyPlan>().Select(plan => PlanPrices.Of(plan, bracket.Top)!.Value.Value),
            Enum.GetValues<CompanyPlan>().Select(plan => bracket.Values[plan])));
    }

    [Fact]
    public async Task A_company_let_in_before_its_boleto_was_paid_owes_it_by_the_day_it_falls_due()
    {
        var scene = FinanceScene.Operation();
        var order = scene.Ordered(FinanceScene.Aurora, "Aurora", FinanceScene.Now, 600m, 100, SiteOrderStatus.Pending, "2026-12-18");
        // at the door, refused, or with nobody inside yet: no sale
        scene.Ordered(FinanceScene.Cedro, "Cedro", FinanceScene.Now, 650m, 100, SiteOrderStatus.Pending, "2026-12-18", EntryStatus.Waiting);
        scene.Ordered(FinanceScene.Cedro, "Cedro", FinanceScene.Now, 650m, 100, SiteOrderStatus.Pending, "2026-12-18", EntryStatus.Blocked);
        scene.Ordered(null, "Ainda sem senha", FinanceScene.Now, 650m, 100, SiteOrderStatus.Pending, "2026-12-18");

        var report = (await Read(scene, null)).Value;

        Assert.Equal((0m, 600m, 0m, 1), (report.Totals.Received, report.Totals.ToReceive, report.Totals.Overdue, report.Totals.SiteSales));
        var sale = Assert.Single(report.Companies.Single(row => row.Id == FinanceScene.Aurora.Id).Sales);
        Assert.Equal((order.Id, new DateOnly(2026, 12, 18), false), (sale.Id, sale.Day, sale.Received));

        // past its day it is late; paid, it came in on the day of the payment
        scene.Finance.Orders[0] = order with { Charge = order.Charge! with { Boleto = order.Charge.Boleto! with { DueOn = new DateOnly(2026, 12, 11) } } };
        Assert.Equal(600m, (await Read(scene, null)).Value.Totals.Overdue);
        scene.Finance.Orders[0] = order with { Status = SiteOrderStatus.Active, PaidAt = FinanceScene.Now };
        report = (await Read(scene, null)).Value;
        Assert.Equal((600m, 0m), (report.Totals.Received, report.Totals.ToReceive));
        Assert.Equal(FinanceScene.Today, Assert.Single(report.Companies.Single(row => row.Id == FinanceScene.Aurora.Id).Sales).Day);
    }

    /// <summary>The report was right when it read every sale there was: whatever the year and whoever bought, it still says that.</summary>
    [Fact]
    public async Task The_report_says_the_same_having_read_only_the_sales_it_needs()
    {
        for (var seed = 0; seed < 20; seed++)
        {
            var scene = Sales(new Random(seed));
            for (var year = 2021; year <= FinanceScene.Today.Year + DirectSaleRules.YearsAhead; year++)
            {
                scene.Finance.ReadsEverything = false;
                var (before, cut) = (scene.Finance.Read, await Read(scene, year));
                var read = scene.Finance.Read - before;
                scene.Finance.ReadsEverything = true;
                Assert.Equal(JsonSerializer.Serialize((await Read(scene, year)).Value), JsonSerializer.Serialize(cut.Value));
                Assert.True(read < scene.Sales.Count + scene.Finance.Orders.Count, $"{read} sales read for {year}");
            }
        }

        // forty companies over six years: some buy every year, some stopped, some owe, some are off
        static FinanceScene Sales(Random random)
        {
            var scene = FinanceScene.Operation();
            for (var index = 0; index < 40; index++)
            {
                var company = new FinanceCompany(Guid.NewGuid(), $"Empresa {index:00}", (CompanyPlan)random.Next(4), IsActive: random.Next(5) > 0, IsDemo: random.Next(10) == 0);
                scene.Finance.Companies.Add(company);
                var last = random.Next(-2_000, 300);
                for (var sale = random.Next(1, 7); sale > 0; sale--)
                {
                    var day = FinanceScene.Today.AddDays(Math.Max(last - random.Next(0, 900), -2_100));
                    var isReceived = day <= FinanceScene.Today && random.Next(8) > 0;
                    var (value, people) = (random.Next(100, 5_000), random.Next(20, 900));
                    if (random.Next(2) == 0) scene.Sold(company, $"{day:yyyy-MM-dd}", value, people, isReceived);
                    else if (isReceived) scene.Ordered(company, company.Name, Brasilia.StartOf(day).AddHours(random.Next(24)), value, people, SiteOrderStatus.Active);
                    else scene.Ordered(company, company.Name, Brasilia.StartOf(day), value, people, SiteOrderStatus.Pending, $"{day:yyyy-MM-dd}");
                }
            }

            return scene;
        }
    }

    /// <summary>Aurora paid by hand, Boreal owes since November, Cedro bought on the site; two orders of the site brought no money.</summary>
    private static FinanceScene SalesOf2026()
    {
        var scene = FinanceScene.Operation();
        scene.Sold(FinanceScene.Aurora, "2026-12-05", 2_000m, 400);
        scene.Sold(FinanceScene.Boreal, "2026-11-20", 900.50m, 30, received: false);
        scene.Ordered(FinanceScene.Cedro, "Cedro Ltda", new DateTimeOffset(2026, 12, 10, 2, 0, 0, TimeSpan.Zero), 650m, 100, SiteOrderStatus.Active);
        scene.Ordered(null, "Ainda Pensando", FinanceScene.Now, 325m, 50, SiteOrderStatus.Pending);
        scene.Ordered(null, "Devolvida", FinanceScene.Now, 325m, 50, SiteOrderStatus.Refunded);
        return scene;
    }

    private static Task<Result<FinanceReport>> Read(FinanceScene scene, int? year) =>
        new GetFinanceReport(scene.Actor, scene.TenantContext, scene.Finance, scene.Clock)
            .HandleAsync(new GetFinanceReportQuery(year), CancellationToken.None);
}
