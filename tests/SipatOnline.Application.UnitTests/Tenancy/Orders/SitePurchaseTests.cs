using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Partners;

namespace SipatOnline.Application.UnitTests.Tenancy.Orders;

/// <summary>A purchase from the checkout to the company's portal, and what must never open one.</summary>
public sealed class SitePurchaseTests
{
    private static readonly PlaceSiteOrderCommand Good = new("Ouro", 120, 1472, "11.222.333/0001-81", "Boa Safra", "boa-safra", "Ana Lima", "Ana@BoaSafra.com.br",
        "(11) 98888-7777", "pix");

    private readonly List<string> journal = [];
    private readonly FakeSiteOrderStore orders = new();
    private readonly FakePaymentGateway gateway = new();
    private readonly FakeOrderTickets tickets = new();
    private readonly FakeTenantStore tenants;
    private readonly FakeAdministrators administrators;
    private readonly FakeAuditTrail audit;
    private readonly BoughtCompanies companies;
    private readonly FixedClock clock = new(CompanyScene.Now);
    private readonly FakePortalAddresses addresses = new();
    private readonly FakeSiteMailOutbox mails;
    private readonly JoiningUnitOfWork work;
    private readonly AuditedChange audited;
    private readonly AccessDates dates;

    public SitePurchaseTests()
    {
        tenants = new FakeTenantStore(journal);
        administrators = new FakeAdministrators(journal);
        audit = new FakeAuditTrail(journal);
        companies = new BoughtCompanies(journal);
        mails = new FakeSiteMailOutbox(journal, clock);
        work = new JoiningUnitOfWork(journal);
        audited = new AuditedChange(work, audit);
        dates = new AccessDates(companies, new FakeAccessHistory(), audited, clock);
    }

    [Fact]
    public async Task The_order_is_the_bracket_at_the_servers_price_with_the_data_cleaned()
    {
        var view = (await Place(Good)).Value;

        var order = orders.Only;
        Assert.Equal((CompanyPlan.Ouro, 150, 1472m, SiteOrderStatus.Pending), (order.Plan, order.People, order.Value, order.Status));
        Assert.Equal(new SiteBuyer("11222333000181", "Boa Safra", "boa-safra", "Ana Lima", "ana@boasafra.com.br", "11988887777"), order.Buyer);
        Assert.Equal(("pay_1", "codigo"), (order.Charge!.Id, order.Charge.PixCode));
        Assert.Equal(tickets.Issue(order.Id), view.Ticket);
    }

    [Fact]
    public async Task A_card_is_paid_on_the_gateways_page_and_one_being_looked_at_holds_every_other_charge()
    {
        Refused.With(await Place(Good with { Method = "card" }), "order.invalid", ErrorKind.Validation);
        gateway.Card = true;

        var view = (await Place(Good with { Method = "card" })).Value;
        Assert.Equal((PaymentMethod.Card, "pagina"), (view.Order.Method, view.Order.Charge!.PageUrl));

        gateway.Set("pay_1", PaymentState.Checking);
        Refused.With(await Change(view.Ticket, "pix"), "order.card.checking", ErrorKind.Conflict);
        Refused.With(await Change(view.Ticket, "card"), "order.card.checking", ErrorKind.Conflict);
        Assert.Single(gateway.Payments);

        // refused by the gateway, the same page goes on waiting; another way to pay takes its place
        gateway.Set("pay_1", PaymentState.Waiting);
        Assert.Equal("pay_1", (await Change(view.Ticket, "card")).Value.Order.Charge!.Id);
        Assert.Equal((PaymentMethod.Pix, "pay_2"), ((await Change(view.Ticket, "pix")).Value.Order.Method, orders.Only.Charge!.Id));
        Assert.Equal(["pay_1"], gateway.Cancelled);
    }

    [Theory]
    [InlineData(PaymentState.Ended)]
    [InlineData(PaymentState.Returned)]
    public async Task A_card_page_that_takes_no_payment_any_more_is_not_shown_and_another_one_is_made(PaymentState state)
    {
        gateway.Card = true;
        var ticket = (await Place(Good with { Method = "card" })).Value.Ticket;
        Assert.Equal("pagina", orders.Only.Charge!.PageAt(clock.GetUtcNow()));

        gateway.Set("pay_1", state);
        await Settle("pay_1");

        Assert.Equal((SiteOrderStatus.Pending, null), (orders.Only.Status, orders.Only.Charge!.PageAt(clock.GetUtcNow())));
        Assert.Equal("pay_2", (await Change(ticket, "card")).Value.Order.Charge!.Id);
    }

    [Fact]
    public async Task A_value_that_is_not_the_servers_is_refused_before_any_charge()
    {
        Refused.With(await Place(Good with { Value = 1 }), "order.price.changed", ErrorKind.Conflict);
        Assert.Equal((0, 0), (orders.Count, gateway.Payments.Count));
    }

    [Theory]
    [InlineData("ops", "tenant.key.invalid", ErrorKind.Validation)]
    [InlineData("OPS", "tenant.key.invalid", ErrorKind.Validation)]
    [InlineData("donima", "order.key.taken", ErrorKind.Conflict)]
    public async Task An_address_in_use_or_of_the_platform_is_refused_before_any_charge(string key, string code, ErrorKind kind)
    {
        tenants.Tenants.Add(SipatOnline.Tenancy.Domain.Tenants.Tenant.Create("donima", "Dônima", CompanyScene.Now).Value);

        Refused.With(await Place(Good with { Key = key }), code, kind);
        Assert.Empty(gateway.Payments);
    }

    [Fact]
    public async Task What_cannot_be_sold_is_refused()
    {
        Refused.With(await Place(Good with { Plan = "Platina" }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { People = 2001 }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Method = "7" }), "order.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Cnpj = "11.222.333/0001-82" }), "order.buyer.invalid", ErrorKind.Validation);
        Refused.With(await Place(Good with { Company = "Boa\nSafra" }), "order.buyer.invalid", ErrorKind.Validation);
        gateway.IsOn = false;
        Refused.With(await Place(Good), "order.payments.off", ErrorKind.Unavailable);
    }

    [Fact]
    public async Task A_gateway_that_is_away_leaves_the_order_waiting_and_says_so()
    {
        gateway.Down = true;

        Refused.With(await Place(Good), "order.gateway.down", ErrorKind.Unavailable);
        Assert.Null(orders.Only.Charge);
    }

    [Fact]
    public async Task The_same_request_sent_again_is_the_same_order_and_the_same_charge()
    {
        var request = Good with { Request = Guid.NewGuid() };
        gateway.Down = true;
        Refused.With(await Place(request), "order.gateway.down", ErrorKind.Unavailable);
        gateway.Down = false;

        var first = (await Place(request)).Value;
        var second = (await Place(request)).Value;

        Assert.Equal((1, 1), (orders.Count, gateway.Payments.Count));
        Assert.Equal((first.Ticket, "pay_1"), (second.Ticket, second.Order.Charge!.Id));
        // the id of the request is the buyer's secret: whoever changes what was bought does not get the order back
        Refused.With(await Place(request with { Email = "outra@boasafra.com.br" }), "order.invalid", ErrorKind.Validation);
    }

    [Fact]
    public async Task A_pix_that_expired_is_charged_again_and_one_still_good_is_not()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        Assert.Equal("pay_1", (await Change(ticket, "pix")).Value.Order.Charge!.Id);

        gateway.Set("pay_1", PaymentState.Ended);

        Assert.Equal("pay_2", (await Change(ticket, "pix")).Value.Order.Charge!.Id);
        Assert.Empty(gateway.Cancelled);

        // the operation changed the account: the code the buyer holds is nobody's
        gateway.Forget("pay_2");
        Assert.Equal("pay_3", (await Change(ticket, "pix")).Value.Order.Charge!.Id);
    }

    [Fact]
    public async Task A_payment_counts_once_and_only_when_the_gateway_says_so()
    {
        await Place(Good);

        Assert.True((await Settle("pay_1")).Value);
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);

        gateway.Set("pay_1", PaymentState.Paid);
        Assert.True((await Settle("pay_1")).Value);
        Assert.True((await Settle("pay_1")).Value);
        Assert.Equal((SiteOrderStatus.Paid, (DateTimeOffset?)CompanyScene.Now), (orders.Only.Status, orders.Only.PaidAt));
    }

    [Fact]
    public async Task A_payment_of_less_than_the_order_or_of_something_else_opens_nothing()
    {
        await Place(Good);

        gateway.Set("pay_1", PaymentState.Paid, value: 1471.99m);
        await Settle("pay_1");
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);

        gateway.Set("pay_1", PaymentState.Paid, value: 1472m, orderId: Guid.NewGuid());
        Assert.False((await Settle("pay_1")).Value);
        Assert.False((await Settle("pay_99")).Value);
        Assert.Equal(SiteOrderStatus.Pending, orders.Only.Status);
    }

    [Fact]
    public async Task A_notice_the_gateway_cannot_confirm_is_refused_so_that_it_comes_again()
    {
        await Place(Good);
        gateway.Down = true;

        Refused.With(await Settle("pay_1"), "order.gateway.down", ErrorKind.Unavailable);
    }

    [Fact]
    public async Task Another_way_to_pay_replaces_the_charge_and_takes_the_old_one_back()
    {
        var ticket = (await Place(Good)).Value.Ticket;

        var changed = await Change(ticket, "boleto");

        Assert.Equal((PaymentMethod.Boleto, "pay_2"), (changed.Value.Order.Method, orders.Only.Charge!.Id));
        Assert.Equal("pay_1", Assert.Single(gateway.Cancelled));
    }

    [Fact]
    public async Task An_order_paid_in_the_meantime_is_settled_instead_of_charged_again()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);

        var changed = await Change(ticket, "boleto");

        Assert.Equal(SiteOrderStatus.Paid, changed.Value.Order.Status);
        Assert.Single(gateway.Payments);
        Assert.Empty(gateway.Cancelled);
    }

    [Fact]
    public async Task Only_a_paid_order_opens_a_company_and_only_one()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        Refused.With(await Activate(ticket), "order.not_paid", ErrorKind.Conflict);
        Refused.With(await Activate("outro"), "order.not_found", ErrorKind.NotFound);
        Assert.Empty(tenants.Tenants);

        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();
        var opened = await Activate(ticket);

        var tenant = Assert.Single(tenants.Tenants);
        Assert.Equal((SiteOrderStatus.Active, (Guid?)tenant.Id.Value), (opened.Value.Order.Status, orders.Only.CompanyId));
        Assert.Equal((tenant.Id, "ana@boasafra.com.br", "Ana Lima", "senha-da-ana"), Assert.Single(administrators.Calls));
        Assert.Equal((CompanyPlan.Ouro, (int?)150), (companies.Saved!.Plan, companies.Saved.MaxPeople));
        // the welcome is asked inside the transaction that opens the company, to leave after the wait for its certificate
        Assert.Equal(new[] { "begin", "add", "settings", "admin", "settings", "audit:tenant.access_until", "audit:tenant.bought", "mail:PortalOpened", "commit" }, journal);
        Assert.Equal(clock.GetUtcNow() + TimeSpan.FromMinutes(12), mails.Rows.Single(row => row.Kind == SiteMailKind.PortalOpened).DueAt);

        Refused.With(await Activate(ticket), "order.already_used", ErrorKind.Conflict);
        Assert.Single(tenants.Tenants);
    }

    [Fact]
    public async Task An_address_taken_after_the_payment_is_refused_without_a_commit()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();

        var refusing = new FakeTenantStore(journal) { Refusal = TenancyErrors.KeyDuplicate };
        Refused.With(await Activate(ticket, store: refusing), "order.key.taken", ErrorKind.Conflict);
        Assert.Equal(new[] { "begin", "add" }, journal);
    }

    [Fact]
    public async Task Another_address_may_be_chosen_when_the_portal_is_created()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");

        Assert.Equal("boa-safra-sp", (await Activate(ticket, key: "boa-safra-sp")).Value.Order.Buyer.Key);
    }

    [Fact]
    public async Task The_operation_s_address_is_refused_when_the_portal_is_created_too()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        journal.Clear();

        Refused.With(await Activate(ticket, key: "ops"), "tenant.key.invalid", ErrorKind.Validation);
        Assert.Empty(tenants.Tenants);
        Assert.Equal(new[] { "begin" }, journal);
    }

    [Fact]
    public async Task The_e_mails_of_a_paid_order_are_asked_once_however_many_notices_come()
    {
        await Place(Good);
        gateway.Set("pay_1", PaymentState.Paid);

        await Settle("pay_1");
        await Settle("pay_1");
        await Settle("pay_1");

        // only the notice that took the order to paid asks for the e-mails, inside its transaction; the others find it paid and change nothing
        Assert.Equal(new[] { "begin", "mail:OrderPaid", "mail:OrderSold", "commit" }, journal);
        Assert.Equal(new[] { SiteMailKind.OrderPaid, SiteMailKind.OrderSold }, mails.Rows.Select(row => row.Kind));
    }

    [Fact]
    public async Task A_pix_paid_while_another_was_being_made_settles_the_order_and_the_new_one_is_taken_back()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        var other = orders.Only.Method == PaymentMethod.Pix ? "boleto" : "pix";
        orders.BeforeCharge = async () =>
        {
            gateway.Set("pay_1", PaymentState.Paid);
            await Settle("pay_1");
        };

        var changed = await Change(ticket, other);

        Assert.Equal((SiteOrderStatus.Paid, "pay_1"), (changed.Value.Order.Status, orders.Only.Charge!.Id));
        Assert.Equal(["pay_2"], gateway.Cancelled.Distinct());
    }

    [Fact]
    public async Task Money_given_back_closes_the_order()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);
        await Settle("pay_1");
        gateway.Set("pay_1", PaymentState.Returned);
        await Settle("pay_1");

        Assert.Equal(SiteOrderStatus.Refunded, orders.Only.Status);
        Refused.With(await Activate(ticket), "order.already_used", ErrorKind.Conflict);
    }

    [Fact]
    public async Task The_buyer_s_check_reads_the_payment_the_notice_did_not_bring()
    {
        var ticket = (await Place(Good)).Value.Ticket;
        gateway.Set("pay_1", PaymentState.Paid);

        Assert.Equal(SiteOrderStatus.Pending, (await Find(ticket, check: false)).Value.Order.Status);
        Assert.Equal(SiteOrderStatus.Paid, (await Find(ticket, check: true)).Value.Order.Status);
    }

    private SettlePayment Settler => new(orders, gateway, new PaidOrder(Door, orders, Renewals, mails), work,
        new LeftCharges(new FakeLooseCharges(gateway), new FakePaidTwiceAlarm()), clock);

    private EntryDoor Door => new(new FakeSiteEntryStore(orders), new CompanySwitch(companies, dates, audited, clock), mails, new FakeMailDesk(), Renewals, clock);

    private RenewalAccess Renewals => new(orders, orders, companies, dates, clock);

    private LastCharge Last => new(orders, gateway, new FakeLooseCharges(gateway), Settler, clock);

    private NextCharge Next => new(gateway, Last, new FakeBoletoCeiling(), mails);

    private Task<Result<SiteOrderView>> Place(PlaceSiteOrderCommand command) =>
        new PlaceSiteOrder(orders, tickets, gateway, new SiteKeys(tenants, addresses, new FakeRenewalTickets()), Next, clock).HandleAsync(command, CancellationToken.None);

    private Task<Result<bool>> Settle(string chargeId) => Settler.HandleAsync(new SettlePaymentCommand(chargeId), CancellationToken.None);

    private Task<Result<SiteOrderView>> Change(string ticket, string method) =>
        new ChangePaymentMethod(orders, tickets, gateway, Last, Next).HandleAsync(new ChangePaymentMethodCommand(ticket, method), CancellationToken.None);

    private Task<Result<SiteOrderView>> Find(string ticket, bool check) =>
        new GetSiteOrder(orders, tickets, Last).HandleAsync(new GetSiteOrderQuery(ticket, check), CancellationToken.None);

    private Task<Result<SiteOrderView>> Activate(string ticket, string? key = null, FakeTenantStore? store = null) =>
        new ActivateSiteOrder(orders, tickets, work,
                new SiteCompanyOpener(store ?? tenants, new NewAddress(store ?? tenants, companies, addresses), administrators, dates, audited, clock),
                mails, new FakeMailDesk())
            .HandleAsync(new ActivateSiteOrderCommand(ticket, "senha-da-ana", key), CancellationToken.None);
}
