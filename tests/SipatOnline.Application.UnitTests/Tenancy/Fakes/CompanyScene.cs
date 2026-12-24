using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.Tenancy.Application;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// One company as the store keeps it, who is asking, and what the audit and the store saw, in the order they saw it:
/// the setting of every test of the operator's company actions.
/// </summary>
internal sealed class CompanyScene
{
    public static readonly Guid CompanyId = Guid.Parse("6f1c2b8e-5d4a-4f3e-9b2c-7a8d9e0f1a2b");

    public static readonly DateTimeOffset Now = new(2026, 12, 9, 12, 0, 0, TimeSpan.Zero);

    /// <summary>On Prata, with room for 50 people, the 3D character on, and active.</summary>
    public static readonly CompanySettings Company = new(CompanyId, "donima", CompanyPlan.Prata, 50, Avatar3dDisabled: false, IsActive: true);

    private CompanyScene(FakeCurrentActor actor, Guid? workingIn, IEnumerable<CompanySettings> companies)
    {
        Actor = actor;
        TenantContext = new FakeTenantContext(workingIn);
        Store = new FakeCompanySettingsStore(Journal, companies);
        Audit = new FakeAuditTrail(Journal);
        Audited = new AuditedChange(new JoiningUnitOfWork(Journal), Audit);
        Operator = new OperationDesk(Actor, TenantContext, Audited, new AuditLines(Actor, TenantContext, Clock));
    }

    public List<string> Journal { get; } = [];

    public FakeCurrentActor Actor { get; }

    public FakeTenantContext TenantContext { get; }

    public FakeCompanySettingsStore Store { get; }

    public FakeAuditTrail Audit { get; }

    public TimeProvider Clock { get; } = new FixedClock(Now);

    /// <summary>The change and its record in one transaction, noted in the journal from "begin" to "commit".</summary>
    public AuditedChange Audited { get; }

    public OperationDesk Operator { get; }

    public CompanyDesk Desk => new(Operator, Store);

    /// <summary>What was written of the company's last open day.</summary>
    public FakeAccessHistory History { get; } = new();

    public AccessDates Dates => new(Store, History, Audited, Clock);

    /// <summary>The operation, on its own address, with the company in the store as given (or as <see cref="Company"/>).</summary>
    public static CompanyScene Operation(CompanySettings? company = null) => new(FakeCurrentActor.Operator, null, [company ?? Company]);

    /// <summary>The operation, with no company in the store.</summary>
    public static CompanyScene OperationWithoutCompanies() => new(FakeCurrentActor.Operator, null, []);

    /// <summary>Someone the operator's actions refuse: a company's administrator, or the operator working inside the company.</summary>
    public static CompanyScene NotTheOperation(bool operatorInsideTheCompany) => operatorInsideTheCompany
        ? new(FakeCurrentActor.Operator, CompanyId, [Company])
        : new(FakeCurrentActor.Administrator, null, [Company]);
}
