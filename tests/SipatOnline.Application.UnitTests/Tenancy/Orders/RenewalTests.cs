using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.Options;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Infrastructure.Mail;
using SipatOnline.Tenancy.Infrastructure.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>
/// Another SIPAT bought from the panel reopens the same company: the date moves, the plan and the limit are the new order's,
/// and nothing ever turns the company on or off. Kept out or given back, it goes back to what it had.
/// </summary>
public sealed class RenewalTests
{
    /// <summary>Closed since the first of December; today is the ninth.</summary>
    private static readonly DateOnly Closed = new(2026, 12, 1);

    /// <summary>Still open until the twentieth.</summary>
    private static readonly DateOnly Open = new(2026, 12, 20);

    [Fact]
    public async Task Paid_renewal_of_a_closed_company_reopens_for_thirty_days_from_today()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        Assert.True((await scene.PayAsync()).IsSuccess);

        Assert.Equal(new DateOnly(2027, 1, 8), scene.Company.AccessUntil);
        // the same company, and no other was made
        Assert.Single(scene.Tenants.Tenants);
        Assert.DoesNotContain("add", scene.Journal);
        Assert.Equal((scene.CompanyId, scene.CompanyId), (scene.Order.RenewsCompanyId, scene.Order.CompanyId));
        var record = scene.Audit.Records.Single(record => record.Action == "tenant.access_until");
        Assert.Equal(("site", "2026-12-01→2027-01-08 · renovação"), (record.ActorId, record.Detail));
    }

    [Fact]
    public async Task Paid_renewal_of_an_open_company_adds_thirty_days()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");

        await scene.PayAsync();

        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);
        Assert.Equal(Open, scene.Order.PreviousAccessUntil);
    }

    [Fact]
    public async Task Of_two_renewals_paid_at_the_same_instant_the_second_adds_its_days_to_the_first()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");
        scene.Companies.WhileWaiting = async companies =>
        {
            companies.WhileWaiting = null;
            await companies.SaveAsync(scene.Company with { AccessUntil = Open.AddDays(30) }, CancellationToken.None);
        };

        await scene.PayAsync();

        Assert.Equal(Open.AddDays(60), scene.Company.AccessUntil);
        Assert.Equal(Open.AddDays(30), scene.Order.PreviousAccessUntil);
    }

    [Fact]
    public async Task Renewal_takes_plan_and_people_of_the_new_order()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        await scene.PayAsync();

        Assert.Equal((CompanyPlan.Ouro, (int?)150), (scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Equal((CompanyPlan.Prata, (int?)50), (scene.Order.PreviousPlan, scene.Order.PreviousPeople));
        Assert.Contains(scene.Audit.Records, record => record.Action == "tenant.plan.changed");
        Assert.Contains(scene.Audit.Records, record => record.Action == "tenant.people_limit.changed");
    }

    [Fact]
    public async Task Applying_twice_adds_once()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();

        await scene.Renewals.ApplyAsync(scene.Order, "site", CancellationToken.None);
        await scene.PayAsync();
        await scene.SayAsync("Paid");

        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);
        Assert.Equal(Open, scene.Order.PreviousAccessUntil);
        Assert.Single(scene.Audit.Records, record => record.Action == "tenant.access_until");
    }

    [Fact]
    public async Task Blocked_renewal_goes_back_to_the_previous_date_plan_and_people()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("boleto");
        Assert.Equal(EntryStatus.Waiting, scene.Order.Entry);
        // the boleto alone opens nothing
        Assert.Equal(Closed, scene.Company.AccessUntil);

        await scene.MoveAsync("Allowed");
        Assert.Equal((new DateOnly(2027, 1, 8), CompanyPlan.Ouro, (int?)150), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));

        await scene.MoveAsync("Blocked");

        Assert.Equal((Closed, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        var undone = scene.Audit.Records.Where(record => record.Action == "tenant.access_until").Last();
        Assert.Equal(("operator-1", "2027-01-08→2026-12-01 · renovação desfeita"), (undone.ActorId, undone.Detail));
        // a renewal of the site is counted by its order, never as a reopening of the operation
        Assert.Equal([(AccessOrigin.Renewal, false), (AccessOrigin.RenewalUndone, false)], scene.History.Changes.Select(change => (change.Origin, change.IsReopening)));

        // paid while the operation keeps it out, it stays out until the operation says otherwise
        await scene.PayAsync();
        Assert.Equal(Closed, scene.Company.AccessUntil);

        // let in again, it reopens once more, from today
        await scene.MoveAsync("Allowed");
        Assert.Equal(new DateOnly(2027, 1, 8), scene.Company.AccessUntil);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Refunded_renewal_goes_back(bool byTheOperation)
    {
        // the operation says where the money is of the orders at its door: the boletos
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync(byTheOperation ? "boleto" : "pix");
        if (byTheOperation) await scene.SayAsync("Paid");
        else await scene.PayAsync();
        Assert.Equal(new DateOnly(2027, 1, 19), scene.Company.AccessUntil);

        if (byTheOperation) Assert.True((await scene.SayAsync("Refunded")).IsSuccess);
        else await scene.GiveBackAsync();

        Assert.Equal(SiteOrderStatus.Refunded, scene.Order.Status);
        Assert.Equal((Open, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Contains(scene.Audit.Records, record => record.Detail == "2027-01-19→2026-12-20 · renovação desfeita");
        Assert.True(scene.Company.IsActive);
    }

    [Fact]
    public async Task Refunded_renewal_never_reopens_again()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.SayAsync("Paid");
        await scene.MoveAsync("Allowed");
        await scene.SayAsync("Refunded");
        await scene.MoveAsync("Blocked");
        Assert.Equal(Open, scene.Company.AccessUntil);

        // let in again, the money that went back opens nothing, and nobody hears that it did
        var told = scene.Mails.Rows.Select(row => row.Id).ToList();
        Assert.True((await scene.MoveAsync("Allowed")).IsSuccess);
        Assert.Equal(told, scene.Mails.Rows.Select(row => row.Id));
        await scene.Renewals.ApplyAsync(scene.Order, "site", CancellationToken.None);

        Assert.Equal((Open, CompanyPlan.Prata, (int?)50), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Null(scene.Order.PreviousPlan);
    }

    [Fact]
    public async Task Undoing_an_older_renewal_after_a_newer_one_takes_back_only_its_own_days()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();
        var first = scene.Order;
        // another SIPAT, of the Diamante plan for 300 people, reopened the company after the first
        var second = first with { Id = Guid.NewGuid(), Plan = CompanyPlan.Diamante, People = 300, PreviousAccessUntil = null, PreviousPlan = null, PreviousPeople = null, RenewedAccessUntil = null };
        await scene.Orders.AddAsync(second, CancellationToken.None);
        await scene.Renewals.ApplyAsync(second, "site", CancellationToken.None);
        Assert.Equal(new DateOnly(2027, 2, 18), scene.Company.AccessUntil);

        await scene.Renewals.RevertAsync(first, "operator-1", CancellationToken.None);

        // the second's days and plan stay: thirty days from where the first started
        Assert.Equal((new DateOnly(2027, 1, 19), CompanyPlan.Diamante, (int?)300), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Contains(scene.Audit.Records, record => record.Detail == "2027-02-18→2027-01-19 · renovação desfeita (só os dias desta renovação)");
        Assert.Equal(AccessOrigin.RenewalDaysTaken, scene.History.Changes[^1].Origin);
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action == "tenant.plan.changed" && record.Detail!.Contains("desfeita", StringComparison.Ordinal));
    }

    [Fact]
    public async Task Undoing_a_renewal_after_the_operation_moved_the_date_takes_back_only_its_days()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.MoveAsync("Allowed");
        // the operation gave ten days more by hand
        await scene.Companies.SaveAsync(scene.Company with { AccessUntil = new DateOnly(2027, 1, 29) }, CancellationToken.None);

        await scene.MoveAsync("Blocked");

        Assert.Equal((new DateOnly(2026, 12, 30), CompanyPlan.Ouro, (int?)150), (scene.Company.AccessUntil, scene.Company.Plan, scene.Company.MaxPeople));
        Assert.Null(scene.Order.PreviousPlan);
    }

    [Fact]
    public async Task Taking_back_the_days_never_goes_before_the_date_the_company_had()
    {
        var scene = new RenewalScene(Open);
        await scene.PlacedAsync("boleto");
        await scene.MoveAsync("Allowed");
        // the operation took days away by hand
        await scene.Companies.SaveAsync(scene.Company with { AccessUntil = new DateOnly(2027, 1, 9) }, CancellationToken.None);

        await scene.MoveAsync("Blocked");

        Assert.Equal(Open, scene.Company.AccessUntil);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Renewal_never_turns_the_company_off_or_on(bool isActive)
    {
        var scene = new RenewalScene(Closed, isActive);
        await scene.PlacedAsync("boleto");

        foreach (var entry in new[] { "Allowed", "Blocked", "Waiting", "Allowed" })
        {
            Assert.True((await scene.MoveAsync(entry)).IsSuccess);
            Assert.Equal(isActive, scene.Company.IsActive);
        }

        await scene.PayAsync();
        await scene.GiveBackAsync();
        // the operator's own switch of the company is not the renewal's door
        await scene.FollowAsync(!isActive);

        Assert.Equal(isActive, scene.Company.IsActive);
        Assert.Equal(EntryStatus.Allowed, scene.Order.Entry);
        Assert.DoesNotContain(scene.Audit.Records, record => record.Action is "tenant.reactivated" or "tenant.deactivated");
    }

    [Fact]
    public async Task Renewal_boleto_asks_the_operation_to_let_it_in_in_its_own_words()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("boleto");

        Assert.Single(scene.Mails.Rows, row => row.Kind == SiteMailKind.EntryRequested && row.Reference == scene.Order.Id);
        var letter = await new EntryRequestedLetter(scene.Orders, new FakeMailDesk()).WriteAsync(scene.Order.Id, CancellationToken.None);
        Assert.NotNull(letter);
        Assert.StartsWith("Renovação pendente: Aurora", letter.Subject, StringComparison.Ordinal);
        Assert.Equal("Renovação pendente", letter.Content.Eyebrow);
        // nobody created a password: the company had one
        Assert.DoesNotContain("senha", letter.Content.Preview + string.Join(' ', letter.Content.Opening), StringComparison.Ordinal);

        // Pix or card never waits at the door
        var paid = new RenewalScene(Closed);
        await paid.PlacedAsync("pix");
        Assert.DoesNotContain(paid.Mails.Rows, row => row.Kind == SiteMailKind.EntryRequested);
    }

    [Fact]
    public async Task Ticket_of_another_purpose_or_expired_is_refused()
    {
        var protection = new EphemeralDataProtectionProvider();
        var clock = new SteppedClock(CompanyScene.Now);
        var renewals = new ProtectedRenewalTickets(protection, Options.Create(new SiteMailOptions()), clock);
        var company = Guid.NewGuid();

        var ticket = renewals.Issue(new RenewalTicketData(company, "Bia Souza", "bia@aurora.test"));
        Assert.Equal(new RenewalTicketData(company, "Bia Souza", "bia@aurora.test"), renewals.Read(ticket));
        // an order's ticket of the same id is not a renewal's
        Assert.Null(renewals.Read(new ProtectedOrderTickets(protection).Issue(company)));
        Assert.Null(renewals.Read(ticket + "x"));
        Assert.Null(renewals.Read(null));

        clock.Now = CompanyScene.Now.AddHours(2).AddSeconds(-1);
        Assert.Equal(company, renewals.Read(ticket)?.CompanyId);
        clock.Now = CompanyScene.Now.AddHours(2);
        Assert.Null(renewals.Read(ticket));

        // and the checkout refuses it, as one of a company that is not there
        var scene = new RenewalScene(Closed);
        var refused = await scene.PlaceAsync(scene.Command("pix", "bilhete-vencido"));
        Refused.With(refused, "order.renewal.invalid", ErrorKind.Validation);
        Assert.Equal("Este link de renovação venceu. Peça outro no painel da empresa.", refused.Error.Message);
        Refused.With(await scene.PlaceAsync(scene.Command("pix", scene.RenewalTickets.Issue(Guid.NewGuid()))), "order.renewal.invalid", ErrorKind.Validation);
        Assert.Equal(0, scene.Orders.Count);
    }

    [Fact]
    public async Task Ticket_carries_who_asked_and_prefills_a_company_that_never_bought_on_the_site()
    {
        var scene = new RenewalScene(Closed);
        var contacts = new FakeRenewalContacts(new() { ["admin-1"] = ("Bia Souza", "bia@aurora.test") });
        var issued = await new IssueRenewalTicket(new FakeTenantContext(scene.CompanyId), FakeCurrentActor.Administrator, contacts, scene.RenewalTickets,
            new FakeMailDesk()).HandleAsync(new IssueRenewalTicketCommand(), CancellationToken.None);
        const string page = "https://sipat.test/contratar#renovar=";
        Assert.StartsWith(page, issued.Value, StringComparison.Ordinal);
        var ticket = issued.Value[page.Length..];

        var checkout = await Checkout(scene, ticket);

        Assert.Equal(new RenewalCheckout("Aurora", "aurora", null, "Bia Souza", "bia@aurora.test"), checkout.Value);
        // on the operation's own address there is no company to renew
        Refused.With(await new IssueRenewalTicket(new FakeTenantContext(null), FakeCurrentActor.Administrator, contacts, scene.RenewalTickets,
            new FakeMailDesk()).HandleAsync(new IssueRenewalTicketCommand(), CancellationToken.None), "order.renewal.no_company", ErrorKind.Forbidden);
    }

    [Fact]
    public async Task Last_buyer_prefills_before_who_asked()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");

        var checkout = await Checkout(scene, scene.RenewalTickets.Issue(new RenewalTicketData(scene.CompanyId, "Bia Souza", "bia@aurora.test")));

        Assert.Equal(new RenewalCheckout("Aurora", "aurora", "11222333000181", "Ana Lima", "ana@aurora.test"), checkout.Value);
        Refused.With(await Checkout(scene, "bilhete-vencido"), "order.renewal.invalid", ErrorKind.Validation);
    }

    private static Task<Result<RenewalCheckout>> Checkout(RenewalScene scene, string ticket) =>
        new GetRenewal(new SiteKeys(scene.Tenants, new FakePortalAddresses(), scene.RenewalTickets), scene.Orders)
            .HandleAsync(new GetRenewalQuery(ticket), CancellationToken.None);

    [Fact]
    public async Task Renewal_order_cannot_be_activated()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();
        scene.Journal.Clear();

        Refused.With(await scene.ActivateAsync(), "order.already_used", ErrorKind.Conflict);

        Assert.Single(scene.Tenants.Tenants);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Paid_renewal_is_told_its_new_date_and_never_asked_for_a_password()
    {
        var scene = new RenewalScene(Closed);
        await scene.PlacedAsync("pix");
        await scene.PayAsync();

        var letter = await new OrderPaidLetter(scene.Orders, new FakeOrderTickets(), new FakeMailDesk(), scene.Companies, new FakePortalAddresses())
            .WriteAsync(scene.Order.Id, CancellationToken.None);

        Assert.NotNull(letter);
        Assert.Contains("Sua SIPAT está aberta de novo até 08/01/2027", string.Join(' ', letter.Content.Opening));
        Assert.DoesNotContain("senha", letter.Content.Action!.Label, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain(scene.Mails.Rows, row => row.Kind == SiteMailKind.PortalOpened);
    }
}
