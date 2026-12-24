using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Companies;

public sealed class ChangeCompanyStatusTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Only_the_operation_on_its_own_address_turns_a_company_off_or_on(bool operatorInsideTheCompany)
    {
        var scene = CompanyScene.NotTheOperation(operatorInsideTheCompany);

        Refused.With(await Handle(scene, isActive: false), "tenant.status.forbidden", ErrorKind.Forbidden);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task An_unknown_company_is_not_found()
    {
        var scene = CompanyScene.OperationWithoutCompanies();

        Refused.With(await Handle(scene, isActive: false), "tenant.status.not_found", ErrorKind.NotFound);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Turning_on_a_company_that_is_on_changes_nothing_and_records_nothing()
    {
        var scene = CompanyScene.Operation();

        var result = await Handle(scene, isActive: true);

        Assert.True(result.IsSuccess);
        // only the entry is looked at, and this company has none
        Assert.Equal(new[] { "begin", "commit" }, scene.Journal);
    }

    [Theory]
    [InlineData(false, "tenant.deactivated")]
    [InlineData(true, "tenant.reactivated")]
    public async Task A_new_status_is_saved_with_its_record(bool isActive, string action)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = !isActive });

        var result = await Handle(scene, isActive);

        Assert.True(result.IsSuccess);
        Assert.Equal(isActive, scene.Store.Row(CompanyScene.CompanyId).IsActive);
        Assert.Equal(new[] { "begin", "save", "audit:" + action, "commit" }, scene.Journal);
    }

    [Theory]
    [InlineData(true, EntryStatus.Allowed)]
    [InlineData(false, EntryStatus.Blocked)]
    public async Task The_entry_of_a_company_of_the_site_says_the_same_as_its_screen(bool isActive, EntryStatus expected)
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = !isActive });
        await orders.AddAsync(Waiting, CancellationToken.None);

        await Handle(scene, isActive);

        Assert.Equal((expected, OrderPaymentStatus.Pending), (orders.Only.Entry, orders.Only.Payment));
        // who is let in hears of it, wherever the operation did it
        Assert.Equal(isActive ? [SiteMailKind.PortalOpened] : Array.Empty<SiteMailKind>(), mails.Rows.Select(row => row.Kind));
    }

    [Fact]
    public async Task The_entry_of_a_company_that_is_already_on_still_follows()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = true });
        await orders.AddAsync(Waiting, CancellationToken.None);

        await Handle(scene, isActive: true);

        Assert.Equal(EntryStatus.Allowed, orders.Only.Entry);
        // the first time a company of the site is let in gives it its thirty days, even when the company was already on
        Assert.Equal(new DateOnly(2027, 1, 8), scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.access_until", "commit" }, scene.Journal);
    }

    [Fact]
    public async Task Turned_on_after_it_was_kept_out_a_company_that_never_came_in_starts_its_thirty_days()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = false, AccessUntil = null });
        await orders.AddAsync(Waiting with { Entry = EntryStatus.Blocked }, CancellationToken.None);

        await Handle(scene, isActive: true);

        Assert.Equal(new DateOnly(2027, 1, 8), scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(CompanyScene.Now, orders.Only.LetInAt);
    }

    [Fact]
    public async Task Turned_on_again_a_company_without_date_stays_without_one()
    {
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = false, AccessUntil = null });
        await orders.AddAsync(Waiting with { Entry = EntryStatus.Blocked, LetInAt = CompanyScene.Now.AddMonths(-3) }, CancellationToken.None);

        await Handle(scene, isActive: true);

        Assert.Null(scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.reactivated", "commit" }, scene.Journal);
    }

    [Fact]
    public async Task Turned_on_again_a_company_that_has_its_date_keeps_it()
    {
        var kept = new DateOnly(2027, 3, 1);
        var scene = CompanyScene.Operation(CompanyScene.Company with { IsActive = false, AccessUntil = kept });
        await orders.AddAsync(Waiting with { Entry = EntryStatus.Blocked }, CancellationToken.None);

        await Handle(scene, isActive: true);

        Assert.Equal(kept, scene.Store.Row(CompanyScene.CompanyId).AccessUntil);
        Assert.Equal(new[] { "begin", "save", "audit:tenant.reactivated", "commit" }, scene.Journal);
    }

    /// <summary>A company of the site that waits to be let in.</summary>
    private static readonly SiteOrder Waiting = new(Guid.CreateVersion7(), CompanyScene.Now, SiteOrderStatus.Pending, CompanyPlan.Prata, 50, 400m,
        new SiteBuyer("11222333000181", "Aurora", "aurora", "Ana Lima", "ana@aurora.test", "11988887777"), PaymentMethod.Boleto,
        CompanyId: CompanyScene.CompanyId, Entry: EntryStatus.Waiting);

    private readonly FakeSiteOrderStore orders = new();
    private readonly FakeSiteMailOutbox mails = new([], new FixedClock(CompanyScene.Now));

    private Task<Result<Done>> Handle(CompanyScene scene, bool isActive) =>
        new ChangeCompanyStatus(scene.Desk, scene.Operator,
                new EntryDoor(new FakeSiteEntryStore(orders), new CompanySwitch(scene.Store, scene.Dates, scene.Audited, scene.Clock), mails, new FakeMailDesk(),
                    new RenewalAccess(orders, orders, scene.Store, scene.Dates, scene.Clock), scene.Clock))
            .HandleAsync(new ChangeCompanyStatusCommand(CompanyScene.CompanyId, isActive), CancellationToken.None);
}
