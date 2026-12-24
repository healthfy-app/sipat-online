using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>The thirty days of a company bought on the site count from the day it opens, never from the day it was bought.</summary>
public sealed class SiteCompanyOpenerAccessTests
{
    private static readonly SiteOrder Order = new(Guid.CreateVersion7(), CompanyScene.Now, SiteOrderStatus.Paid, CompanyPlan.Prata, 50, 400m,
        new SiteBuyer("11222333000181", "Aurora", "aurora", "Ana Lima", "ana@aurora.test", "11988887777"), PaymentMethod.Pix);

    private readonly List<string> journal = [];
    private readonly FakeAuditTrail audit;
    private readonly BoughtCompanies companies;
    private readonly FakeAccessHistory history = new();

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
        Assert.Equal((AccessOrigin.Purchase, (DateOnly?)null, (DateOnly?)new DateOnly(2027, 2, 14)),
            (Assert.Single(history.Changes).Origin, history.Changes[0].Before, history.Changes[0].After));
        // all of it in one transaction, and the purchase is not after the date it gave
        Assert.Equal(["begin", "add", "settings", "admin", "settings", "audit:tenant.access_until", "audit:tenant.bought", "commit"], journal);
        Assert.True(audit.Records.Single(line => line.Action == "tenant.bought").OccurredAt <= record.OccurredAt);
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
        Assert.Empty(history.Changes);
    }

    private Task<Result<Tenant>> Open(SiteOrder order, DateTimeOffset now)
    {
        var (clock, tenants, audited) = (new FixedClock(now), new FakeTenantStore(journal), new AuditedChange(new JoiningUnitOfWork(journal), audit));
        return new SiteCompanyOpener(tenants, new NewAddress(tenants, companies, new FakePortalAddresses()), new FakeAdministrators(journal),
            new AccessDates(companies, history, audited, clock), audited, clock).OpenAsync(order, "senha-da-ana", CancellationToken.None);
    }
}
