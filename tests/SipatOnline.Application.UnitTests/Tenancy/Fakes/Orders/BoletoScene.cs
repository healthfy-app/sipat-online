using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;

/// <summary>
/// The site and the operation around one purchase by boleto: the buyer issues it, chooses the password and pays, and the
/// operation lets the company in and says where the money is, each whenever it wants.
/// </summary>
internal sealed class BoletoScene
{
    public const string Address = "203.0.113.7";

    public static readonly PlaceSiteOrderCommand Good = new("Ouro", 120, 1472, "11.222.333/0001-81", "Boa Safra", "boa-safra", "Ana Lima",
        "ana@boasafra.com.br", "(11) 98888-7777", "boleto", Address: Address);

    private readonly FakeOrderTickets tickets = new();
    private readonly FakeMailDesk desk = new();

    public BoletoScene(FakeCurrentActor? actor = null, Guid? workingIn = null)
    {
        Entries = new FakeSiteEntryStore(Orders);
        Gateway = new FakePaymentGateway { Clock = Clock };
        Loose = new FakeLooseCharges(Gateway);
        Tenants = new FakeTenantStore(Journal);
        Companies = new BoughtCompanies(Journal);
        Audit = new FakeAuditTrail(Journal);
        Mails = new FakeSiteMailOutbox(Journal, Clock);
        Work = new JoiningUnitOfWork(Journal);
        Audited = new AuditedChange(Work, Audit);
        Dates = new AccessDates(Companies, History, Audited, Clock);
        Renewals = new RenewalAccess(Orders, Orders, Companies, Dates, Clock);
        Door = new EntryDoor(Entries, new CompanySwitch(Companies, Dates, Audited, Clock), Mails, desk, Renewals, Clock);
        var (asking, context) = (actor ?? FakeCurrentActor.Operator, new FakeTenantContext(workingIn));
        Desk = new EntryDesk(new OperationDesk(asking, context, Audited, new AuditLines(asking, context, Clock)), Clock);
    }

    public List<string> Journal { get; } = [];

    public SteppedClock Clock { get; } = new(CompanyScene.Now);

    public FakeSiteOrderStore Orders { get; } = new();

    public FakeSiteEntryStore Entries { get; }

    public FakePartnerTickets PartnerTickets { get; } = new();

    public FakePaymentGateway Gateway { get; }

    public FakeTenantStore Tenants { get; }

    public BoughtCompanies Companies { get; }

    public FakeAuditTrail Audit { get; }

    public FakeSiteMailOutbox Mails { get; }

    public FakeBoletoCeiling Ceiling { get; } = new();

    public FakePaidTwiceAlarm Alarm { get; } = new();

    public FakeLooseCharges Loose { get; }

    public SiteOrder Order => Orders.Only;

    public string Ticket => tickets.Issue(Order.Id);

    /// <summary>What was written of the companies' last open days.</summary>
    public FakeAccessHistory History { get; } = new();

    private JoiningUnitOfWork Work { get; }

    private AuditedChange Audited { get; }

    private AccessDates Dates { get; }

    private RenewalAccess Renewals { get; }

    private EntryDoor Door { get; }

    private EntryDesk Desk { get; }

    private EntryLines Lines => new(new FakeKnownCompanies(), Clock);

    private PaidOrder Paid => new(Door, Orders, Renewals, Mails);

    private SettlePayment Settler => new(Orders, Gateway, Paid, Work, new LeftCharges(Loose, Alarm), Clock);

    private LastCharge Last => new(Orders, Gateway, Loose, Settler, Clock);

    private NextCharge Next => new(Gateway, Last, Ceiling, Mails);

    /// <summary>A scene with the boleto already issued and nothing noted yet.</summary>
    public static async Task<BoletoScene> IssuedAsync(FakeCurrentActor? actor = null, Guid? workingIn = null)
    {
        var scene = new BoletoScene(actor, workingIn);
        Assert.True((await scene.PlaceAsync(Good)).IsSuccess);
        scene.Journal.Clear();
        return scene;
    }

    /// <summary>A scene with the password already created, the company waiting at the door, and nothing noted yet.</summary>
    public static async Task<BoletoScene> WaitingAsync(FakeCurrentActor? actor = null, Guid? workingIn = null)
    {
        var scene = await IssuedAsync(actor, workingIn);
        Assert.True((await scene.ActivateAsync()).IsSuccess);
        scene.Journal.Clear();
        return scene;
    }

    public Task<Result<SiteOrderView>> PlaceAsync(PlaceSiteOrderCommand command) =>
        new PlaceSiteOrder(Orders, tickets, Gateway, new SiteKeys(Tenants, new FakePortalAddresses(), new FakeRenewalTickets(), PartnerTickets), Next, Clock).HandleAsync(command, CancellationToken.None);

    public Task<Result<SiteOrderView>> ChangeAsync(string method) => new ChangePaymentMethod(Orders, tickets, Gateway, Last, Next)
        .HandleAsync(new ChangePaymentMethodCommand(Ticket, method, Address), CancellationToken.None);

    public Task<Result<SiteOrderView>> ActivateAsync() => new ActivateSiteOrder(Orders, tickets, Work,
            new SiteCompanyOpener(Tenants, new NewAddress(Tenants, Companies, new FakePortalAddresses()), new FakeAdministrators(Journal), Dates, Audited, Clock),
            Mails, desk)
        .HandleAsync(new ActivateSiteOrderCommand(Ticket, "senha-da-ana", null), CancellationToken.None);

    public Task<Result<bool>> SettleAsync(string? charge = null) =>
        Settler.HandleAsync(new SettlePaymentCommand(charge ?? Order.Charge!.Id), CancellationToken.None);

    /// <summary>The bank told the gateway of the payment, and the server asked.</summary>
    public Task<Result<bool>> BankPaysAsync()
    {
        Gateway.Set(Order.Charge!.Id, PaymentState.Paid);
        return SettleAsync();
    }

    public Task<Result<BoletoFile>> FileAsync(IBoletoGateway boletos) =>
        new GetBoletoFile(Orders, tickets, boletos).HandleAsync(new GetBoletoFileQuery(Ticket), CancellationToken.None);

    public Task<Result<EntryLine>> MoveAsync(string entry) =>
        new ChangeEntry(Desk, Orders, Door, Lines).HandleAsync(new ChangeEntryCommand(Order.Id, entry), CancellationToken.None);

    public Task<Result<EntryLine>> SayAsync(string payment) =>
        new SayPayment(Desk, Orders, Entries, Paid, Lines).HandleAsync(new SayPaymentCommand(Order.Id, payment), CancellationToken.None);

    public Task<Result<EntryBook>> ListAsync() => new ListEntries(Desk, Entries, desk, Lines).HandleAsync(new ListEntriesQuery(), CancellationToken.None);

    public Task<Result<EntryPage>> PageAsync(EntryFilter filter, int offset = 0, int limit = PageRequest.MaximumLimit) =>
        new ReadEntryPage(Desk, Entries, desk, Lines).HandleAsync(new ReadEntryPageQuery(filter, new PageRequest(offset, limit)), CancellationToken.None);

    public Task<Result<int>> CountAsync() => new CountWaitingEntries(Desk, Entries).HandleAsync(new CountWaitingEntriesQuery(), CancellationToken.None);
}
