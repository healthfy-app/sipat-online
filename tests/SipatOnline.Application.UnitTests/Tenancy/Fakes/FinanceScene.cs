using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Finance;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// The operation's finance on 12/12/2026 in Brasília: three made-up companies, the sales and orders each test puts in,
/// who is asking, and what the audit and the store saw, in the order they saw it.
/// </summary>
internal sealed class FinanceScene
{
    /// <summary>Noon in Brasília.</summary>
    public static readonly DateTimeOffset Now = new(2026, 12, 12, 15, 0, 0, TimeSpan.Zero);

    public static readonly DateOnly Today = new(2026, 12, 12);

    public static readonly FinanceCompany Aurora = new(Guid.Parse("a0000000-0000-4000-8000-000000000001"), "Aurora", CompanyPlan.Prata, IsActive: true);

    public static readonly FinanceCompany Boreal = new(Guid.Parse("b0000000-0000-4000-8000-000000000002"), "Boreal", CompanyPlan.Ouro, IsActive: true);

    /// <summary>Turned off: it still shows what it paid, and is not expected to buy again.</summary>
    public static readonly FinanceCompany Cedro = new(Guid.Parse("c0000000-0000-4000-8000-000000000003"), "Cedro", CompanyPlan.Bronze, IsActive: false);

    private FinanceScene(FakeCurrentActor actor, Guid? workingIn)
    {
        Actor = actor;
        TenantContext = new FakeTenantContext(workingIn);
        Sales = new FakeDirectSaleStore(Journal);
        Finance = new FakeFinanceQueries([Aurora, Boreal, Cedro], Sales);
        Audit = new FakeAuditTrail(Journal);
        Operator = new OperationDesk(Actor, TenantContext, new AuditedChange(new JoiningUnitOfWork(Journal), Audit), new AuditLines(Actor, TenantContext, Clock));
    }

    public List<string> Journal { get; } = [];

    public FakeCurrentActor Actor { get; }

    public FakeTenantContext TenantContext { get; }

    public FakeDirectSaleStore Sales { get; }

    public FakeFinanceQueries Finance { get; }

    public FakeAuditTrail Audit { get; }

    public OperationDesk Operator { get; }

    public TimeProvider Clock { get; } = new FixedClock(Now);

    /// <summary>The operation, on its own address.</summary>
    public static FinanceScene Operation() => new(FakeCurrentActor.Operator, null);

    /// <summary>Someone the finance refuses: a company's administrator, or the operator working inside a company.</summary>
    public static FinanceScene NotTheOperation(bool operatorInsideTheCompany) => operatorInsideTheCompany
        ? new(FakeCurrentActor.Operator, Aurora.Id)
        : new(FakeCurrentActor.Administrator, null);

    /// <summary>A sale written by hand, already in the store.</summary>
    public DirectSale Sold(FinanceCompany company, string day, decimal value, int people, bool received = true, string? note = null)
    {
        var sale = new DirectSale(Guid.NewGuid(), company.Id, company.Name, value, people, DateOnly.Parse(day), received, note,
            Now.AddMinutes(Sales.Count));
        Sales.Seed(sale);
        return sale;
    }

    /// <summary>An order of the site as the store hands it over, paid at that moment unless it is still waiting.</summary>
    /// <param name="dueOn">The day its boleto falls due, for one bought by boleto, whose company was let in unless told otherwise.</param>
    public SiteOrder Ordered(FinanceCompany? company, string buyer, DateTimeOffset at, decimal value, int people, SiteOrderStatus status,
        string? dueOn = null, EntryStatus entry = EntryStatus.Allowed)
    {
        var order = new SiteOrder(Guid.NewGuid(), at.AddHours(-1), status, company?.Plan ?? CompanyPlan.Bronze, people, value,
            new SiteBuyer("11222333000181", buyer, "buyer", "Quem Comprou", "compras@example.com", "11999990000"), PaymentMethod.Pix,
            PaidAt: status == SiteOrderStatus.Pending ? null : at, CompanyId: company?.Id);
        if (dueOn is not null)
        {
            order = order with
            {
                Method = PaymentMethod.Boleto,
                Charge = new PaymentCharge("boleto", null, null, null, at.AddDays(40), new BoletoSlip("linha", DateOnly.Parse(dueOn))),
                Entry = entry,
            };
        }

        Finance.Orders.Add(order);
        return order;
    }
}
