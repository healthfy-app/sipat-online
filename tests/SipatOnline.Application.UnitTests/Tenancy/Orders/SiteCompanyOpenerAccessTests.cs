using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>The thirty days of a company bought on the site count from the day it opens, never from the day it was bought.</summary>
public sealed class SiteCompanyOpenerAccessTests
{
    private static readonly SiteOrder Order = new(Guid.CreateVersion7(), CompanyScene.Now, SiteOrderStatus.Paid, CompanyPlan.Prata, 50, 400m,
        new SiteBuyer("11222333000181", "Aurora", "aurora", "Ana Lima", "ana@aurora.test", "11988887777"), PaymentMethod.Pix);

    private readonly List<string> journal = [];
    private readonly FakeAuditTrail audit;
    private readonly BoughtCompanies companies;

    public SiteCompanyOpenerAccessTests()
    {
        audit = new FakeAuditTrail(journal);
        companies = new BoughtCompanies(journal);
    }

    [Fact]
    public async Task Paid_order_opens_with_thirty_days()
    {
        // 09:00 in Brasília on the 15th
        var opened = await Open(Order, new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero));

        Assert.True(opened.IsSuccess);
        Assert.Equal(new DateOnly(2027, 2, 14), companies.Saved!.AccessUntil);
        Assert.True(companies.Saved.IsActive);
        var record = audit.Records.Single(record => record.Action == "tenant.access_until");
        Assert.Equal(("site", "sem prazo→2027-02-14 · compra"), (record.ActorId, record.Detail));
        // the date and its record go to the database together
        Assert.Equal(["audit:tenant.bought", "audit:tenant.access_until", "settings"], journal.Where(line => line.StartsWith("audit") || line == "settings"));
    }

    [Fact]
    public async Task The_day_turns_at_midnight_in_Brasilia()
    {
        // 22:00 in Brasília on the 15th is already the 16th in UTC
        await Open(Order, new DateTimeOffset(2027, 1, 16, 1, 0, 0, TimeSpan.Zero));

        Assert.Equal(new DateOnly(2027, 2, 14), companies.Saved!.AccessUntil);
    }

    [Fact]
    public async Task Boleto_waiting_opens_without_date()
    {
        var opened = await Open(Order with { Entry = EntryStatus.Waiting }, new DateTimeOffset(2027, 1, 15, 12, 0, 0, TimeSpan.Zero));

        Assert.True(opened.IsSuccess);
        Assert.Null(companies.Saved!.AccessUntil);
        Assert.False(companies.Saved.IsActive);
        Assert.DoesNotContain(audit.Records, record => record.Action == "tenant.access_until");
    }

    private Task<SipatOnline.BuildingBlocks.Domain.Result<SipatOnline.Tenancy.Domain.Tenants.Tenant>> Open(SiteOrder order, DateTimeOffset now) =>
        new SiteCompanyOpener(new FakeTenantStore(journal), new FakeAdministrators(journal), companies, audit, new FakePortalAddresses(), new FixedClock(now))
            .OpenAsync(order, "senha-da-ana", CancellationToken.None);
}
