using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>
/// Aurora, a company that already exists, buys another SIPAT from its own panel: the ticket, the order, the payment and what
/// the operation decides at the door, each whenever the test wants.
/// </summary>
internal sealed class RenewalScene
{
    public const string Address = "203.0.113.9";

    private readonly FakeOrderTickets tickets = new();
    private readonly FakeMailDesk desk = new();

    public RenewalScene(DateOnly? accessUntil, bool isActive = true)
    {
        var tenant = Tenant.Create("aurora", "Aurora", CompanyScene.Now.AddMonths(-3)).Value;
        CompanyId = tenant.Id.Value;
        Tenants = new FakeTenantStore(Journal, tenant);
        Companies = new FakeCompanySettingsStore(Journal,
            [new CompanySettings(CompanyId, "aurora", CompanyPlan.Prata, 50, Avatar3dDisabled: false, IsActive: isActive, AccessUntil: accessUntil)]);
        Entries = new FakeSiteEntryStore(Orders);
        Gateway = new FakePaymentGateway { Clock = Clock };
        Audit = new FakeAuditTrail(Journal);
        Mails = new FakeSiteMailOutbox(Journal, Clock);
        Work = new JoiningUnitOfWork(Journal);
        Audited = new AuditedChange(Work, Audit);
        Dates = new AccessDates(Companies, History, Audited, Clock);
        Renewals = new RenewalAccess(Orders, Orders, Companies, Dates, Clock);
        Door = new EntryDoor(Entries, new CompanySwitch(Companies, Dates, Audited, Clock), Mails, desk, Renewals, Clock);
        Desk = new EntryDesk(new OperationDesk(FakeCurrentActor.Operator, new FakeTenantContext(null), Audited, new AuditLines(FakeCurrentActor.Operator, new FakeTenantContext(null), Clock)), Clock);
    }

    public Guid CompanyId { get; }

    public List<string> Journal { get; } = [];

    public SteppedClock Clock { get; } = new(CompanyScene.Now);

    public FakeSiteOrderStore Orders { get; } = new();

    public FakeSiteEntryStore Entries { get; }

    public FakePaymentGateway Gateway { get; }

    public FakeTenantStore Tenants { get; }

    public FakeCompanySettingsStore Companies { get; }

    public FakeAuditTrail Audit { get; }

    public FakeSiteMailOutbox Mails { get; }

    public FakeRenewalTickets RenewalTickets { get; } = new();

    public RenewalAccess Renewals { get; }

    public CompanySettings Company => Companies.Row(CompanyId);

    public SiteOrder Order => Orders.Only;

    /// <summary>What was written of the companies' last open days.</summary>
    public FakeAccessHistory History { get; } = new();

    private JoiningUnitOfWork Work { get; }

    private AuditedChange Audited { get; }

    private AccessDates Dates { get; }

    private EntryDoor Door { get; }

    private EntryDesk Desk { get; }

    private EntryLines Lines => new(new FakeKnownCompanies(), Clock);

    private PaidOrder Paid => new(Door, Orders, Renewals, Mails);

    private SettlePayment Settler => new(Orders, Gateway, Paid, Work, new LeftCharges(new FakeLooseCharges(Gateway), new FakePaymentAlarm()), Clock);

    private LastCharge Last => new(Orders, Gateway, new FakeLooseCharges(Gateway), Settler, Clock);

    private NextCharge Next => new(Gateway, Last, new FakeBoletoCeiling(), Mails);

    /// <summary>Another SIPAT of the Ouro plan for 120 people, at the price of the site, with the company's own ticket unless another is given.</summary>
    public PlaceSiteOrderCommand Command(string method, string? ticket = null) => new("Ouro", 120, 1472, "11.222.333/0001-81", "Aurora", null, "Ana Lima",
        "ana@aurora.test", "(11) 98888-7777", method, Guid.NewGuid(), Address, ticket ?? RenewalTickets.Issue(CompanyId));

    public Task<Result<SiteOrderView>> PlaceAsync(PlaceSiteOrderCommand command) =>
        new PlaceSiteOrder(Orders, tickets, Gateway, new SiteKeys(Tenants, new FakePortalAddresses(), RenewalTickets, new FakePartnerTickets()), Next, Clock)
            .HandleAsync(command, CancellationToken.None);

    /// <summary>The order placed and nothing noted yet.</summary>
    public async Task<SiteOrder> PlacedAsync(string method)
    {
        Assert.True((await PlaceAsync(Command(method))).IsSuccess);
        Journal.Clear();
        Audit.Records.Clear();
        return Order;
    }

    /// <summary>The bank told the gateway of the payment, and the server asked.</summary>
    public Task<Result<bool>> PayAsync()
    {
        Gateway.Set(Order.Charge!.Id, PaymentState.Paid);
        return Settler.HandleAsync(new SettlePaymentCommand(Order.Charge!.Id), CancellationToken.None);
    }

    /// <summary>The gateway gave the payment back, and the server asked.</summary>
    public Task<Result<bool>> GiveBackAsync()
    {
        Gateway.Set(Order.Charge!.Id, PaymentState.Returned);
        return Settler.HandleAsync(new SettlePaymentCommand(Order.Charge!.Id), CancellationToken.None);
    }

    public Task<Result<EntryLine>> MoveAsync(string entry) =>
        new ChangeEntry(Desk, Orders, Door, Lines).HandleAsync(new ChangeEntryCommand(Order.Id, entry), CancellationToken.None);

    public Task<Result<EntryLine>> SayAsync(string payment) =>
        new SayPayment(Desk, Orders, Entries, Paid, Lines).HandleAsync(new SayPaymentCommand(Order.Id, payment), CancellationToken.None);

    public Task<Result<SiteOrderView>> ActivateAsync() => new ActivateSiteOrder(Orders, tickets, Work,
            new SiteCompanyOpener(Tenants, new NewAddress(Tenants, Companies, new FakePortalAddresses()), new FakeAdministrators(Journal), Dates, Audited, Clock), Mails, desk)
        .HandleAsync(new ActivateSiteOrderCommand(tickets.Issue(Order.Id), "senha-da-ana", null), CancellationToken.None);

    /// <summary>The operator turns the company on or off on its own screen.</summary>
    public Task FollowAsync(bool isActive) => Door.FollowAsync(CompanyId, isActive, "operator-1", CancellationToken.None);
}
