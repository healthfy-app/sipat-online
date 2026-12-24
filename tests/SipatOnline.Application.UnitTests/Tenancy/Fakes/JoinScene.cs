using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// Aurora bought its first SIPAT three months ago and closed on the first of December. Today, the ninth, somebody of Aurora
/// buys again through the common checkout, as if it were a new company: the order, and what the operation does with it.
/// </summary>
internal sealed class JoinScene
{
    public const string Cnpj = "11222333000181";

    /// <summary>The last open day of Aurora.</summary>
    public static readonly DateOnly Closed = new(2026, 12, 1);

    private readonly FakeMailDesk desk = new();

    public JoinScene(bool isActive = true)
    {
        Companies = new FakeCompanySettingsStore(Journal,
        [
            new CompanySettings(ExistingId, "aurora", CompanyPlan.Prata, 50, Avatar3dDisabled: false, IsActive: isActive, AccessUntil: Closed),
            // the company the new order opened, when its buyer created the password
            new CompanySettings(MadeId, "aurora-2", CompanyPlan.Ouro, 150, Avatar3dDisabled: false, IsActive: true, AccessUntil: new DateOnly(2027, 1, 8)),
        ]);
        Entries = new FakeSiteEntryStore(Orders);
        Audit = new FakeAuditTrail(Journal);
        Mails = new FakeSiteMailOutbox(Journal, Clock);
        Work = new JoiningUnitOfWork(Journal);
        Audited = new AuditedChange(Work, Audit);
        Dates = new AccessDates(Companies, History, Audited, Clock);
        Renewals = new RenewalAccess(Orders, Orders, Companies, Dates, Clock);
        Door = new EntryDoor(Entries, new CompanySwitch(Companies, Dates, Audited, Clock), Mails, desk, Renewals, Clock);
        Operation = new OperationDesk(FakeCurrentActor.Operator, new FakeTenantContext(null), Audited, new AuditLines(FakeCurrentActor.Operator, new FakeTenantContext(null), Clock));
        Desk = new EntryDesk(Operation, Clock);
        Lines = new EntryLines(Known, Clock);
        First = new SiteOrder(Guid.NewGuid(), CompanyScene.Now.AddMonths(-3), SiteOrderStatus.Active, CompanyPlan.Prata, 50, 500, Buyer("aurora"),
            PaymentMethod.Pix, PaidAt: CompanyScene.Now.AddMonths(-3), CompanyId: ExistingId);
        Orders.Seed(First);
        Known.Rows.Add(new KnownOrder(First.Id, Cnpj, First.CreatedAt, new KnownCompany(ExistingId, "Aurora")));
    }

    public Guid ExistingId { get; } = Guid.NewGuid();

    public Guid MadeId { get; } = Guid.NewGuid();

    public List<string> Journal { get; } = [];

    public SteppedClock Clock { get; } = new(CompanyScene.Now);

    public FakeSiteOrderStore Orders { get; } = new();

    public FakeSiteEntryStore Entries { get; }

    public FakeCompanySettingsStore Companies { get; }

    public FakeAuditTrail Audit { get; }

    public FakeSiteMailOutbox Mails { get; }

    public FakeKnownCompanies Known { get; } = new();

    public FakeJoinAlarm Alarm { get; } = new();

    public EntryLines Lines { get; }

    /// <summary>Aurora's first order, the one that opened it.</summary>
    public SiteOrder First { get; }

    public CompanySettings Existing => Companies.Row(ExistingId);

    public CompanySettings Made => Companies.Row(MadeId);

    /// <summary>What was written of the companies' last open days.</summary>
    public FakeAccessHistory History { get; } = new();

    private JoiningUnitOfWork Work { get; }

    private AuditedChange Audited { get; }

    private AccessDates Dates { get; }

    private RenewalAccess Renewals { get; }

    private EntryDoor Door { get; }

    private OperationDesk Operation { get; }

    private EntryDesk Desk { get; }

    private PaidOrder Paid => new(Door, Orders, Renewals, Mails);

    /// <summary>The new order, of the Ouro plan for 150 people, as a test wants it, with nothing noted yet.</summary>
    public async Task<SiteOrder> NewAsync(Func<SiteOrder, SiteOrder> shape)
    {
        var order = shape(new SiteOrder(Guid.NewGuid(), CompanyScene.Now, SiteOrderStatus.Pending, CompanyPlan.Ouro, 150, 981, Buyer("aurora-2"),
            PaymentMethod.Card));
        Assert.True(await Orders.AddAsync(order, CancellationToken.None));
        Journal.Clear();
        return order;
    }

    /// <summary>Paid by card, before its buyer created the password: there is no company of it yet.</summary>
    public Task<SiteOrder> PaidAsync() => NewAsync(order => order with { Status = SiteOrderStatus.Paid, PaidAt = CompanyScene.Now });

    /// <summary>Paid by card, and its buyer created the password: it opened a company of its own.</summary>
    public Task<SiteOrder> PaidWithItsCompanyAsync() =>
        NewAsync(order => order with { Status = SiteOrderStatus.Active, PaidAt = CompanyScene.Now, CompanyId = MadeId });

    /// <summary>A boleto issued and not paid, at the door, before its buyer created the password.</summary>
    public Task<SiteOrder> WaitingBoletoAsync() => NewAsync(order => order with
    {
        Method = PaymentMethod.Boleto,
        Charge = new PaymentCharge("pay_aurora", null, null, null, CompanyScene.Now.AddDays(10), new BoletoSlip("0019", new DateOnly(2026, 12, 14))),
        Entry = EntryStatus.Waiting,
    });

    public SiteOrder Order(Guid id) => Orders.All.Single(order => order.Id == id);

    public Task<Result<EntryLine>> JoinAsync(Guid order, Guid? company = null) =>
        new JoinOrderToCompany(Desk, Orders, Companies, new CompanyJoin(Orders, Orders, Renewals, new MadeCompanyOff(Status, Audited, Alarm, Clock)), Lines)
            .HandleAsync(new JoinOrderToCompanyCommand(order, company ?? ExistingId), CancellationToken.None);

    public Task<Result<EntryLine>> SayAsync(Guid order, string payment) =>
        new SayPayment(Desk, Orders, Entries, Paid, Lines).HandleAsync(new SayPaymentCommand(order, payment), CancellationToken.None);

    public Task<Result<EntryLine>> MoveAsync(Guid order, string entry) =>
        new ChangeEntry(Desk, Orders, Door, Lines).HandleAsync(new ChangeEntryCommand(order, entry), CancellationToken.None);

    /// <summary>The first page of the operation's list of the sales of the site.</summary>
    public Task<Result<Page<EntryLine>>> ListSalesAsync() => new ReadSiteOrderPage(FakeCurrentActor.Operator, new FakeTenantContext(null), Orders, Lines)
        .HandleAsync(new ReadSiteOrderPageQuery(new SiteOrderFilter(), new PageRequest(0, PageRequest.MaximumLimit)), CancellationToken.None);

    private ChangeCompanyStatus Status => new(new CompanyDesk(Operation, Companies), Operation, Door);

    private static SiteBuyer Buyer(string key) => new(Cnpj, "Aurora", key, "Ana Lima", "ana@aurora.test", "11988887777");
}
