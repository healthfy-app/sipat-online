using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Platform;

/// <summary>The operation's lists, seen by someone with the roles and the company given.</summary>
internal sealed class PlatformDirectoryWorld : ICurrentActor, ITenantContext, IPlatformCompanyQueries, IPlatformUserQueries, IPlatformEmployeeQueries,
    IAccountAccessStore, IAdministrationGuard, IApplicationUnitOfWork, IAuditTrail
{
    private readonly HashSet<string> roles;

    public PlatformDirectoryWorld(string? userId = "operador", TenantId? tenant = null, params string[] roles)
    {
        UserId = userId;
        CurrentTenantId = tenant;
        this.roles = roles.Length == 0 ? [PlatformRoles.PlatformOperator] : [.. roles];
        var operation = new PlatformOperatorCheck(this, this);
        Companies = new ListPlatformCompanies(operation, this);
        Company = new GetPlatformCompany(operation, this);
        Users = new ListPlatformUsers(operation, this);
        Employees = new ListPlatformEmployees(operation, this);
        Change = new ChangePlatformEmployees(operation, this, new AccountAccess(this, this, new FakeCoordination(), Arrival),
            new AuditedChange(this, this), new AuditLines(this, this, new FixedClock(DateTimeOffset.UnixEpoch)));
    }

    public string? UserId { get; }
    public TenantId? CurrentTenantId { get; }
    public ListPlatformCompanies Companies { get; }
    public GetPlatformCompany Company { get; }
    public ListPlatformUsers Users { get; }
    public ListPlatformEmployees Employees { get; }
    public ChangePlatformEmployees Change { get; }
    public FakeArrival Arrival { get; } = new();

    public PlatformUserSearch? AskedUsers { get; private set; }
    public bool CompanyExists { get; set; } = true;
    public bool CompanyActive { get; set; } = true;
    /// <summary>The ones leaving administer the company, and nobody else does.</summary>
    public bool LeavesNoAdministrator { get; set; }
    public (Guid Tenant, Guid[] Ids, bool Active)? AskedStatus { get; private set; }
    public List<AuditRecord> Audit { get; } = [];
    public bool Committed { get; private set; }

    public bool IsInRole(string role) => roles.Contains(role);

    public Task<bool> ExistsAsync(TenantId companyId, CancellationToken cancellationToken) => Task.FromResult(CompanyExists);

    public Task<PlatformCompanyReference?> FindAsync(TenantId companyId, CancellationToken cancellationToken) =>
        Task.FromResult(CompanyExists ? new PlatformCompanyReference(companyId, "acme", "Acme", CompanyActive) : null);

    public Task<PlatformCompanyOverview?> OverviewAsync(TenantId companyId, CancellationToken cancellationToken) => Task.FromResult(CompanyExists ? Overview(companyId.Value) : null);

    public Task<IReadOnlyList<PlatformCompanyOverview>> ByEmployeeCountAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlatformCompanyOverview>>([Overview(Guid.NewGuid())]);

    private PlatformCompanyOverview Overview(Guid companyId) => new(companyId, "acme", "Acme", CompanyActive, DateTimeOffset.UnixEpoch, 3, 1, 4, "Diamante",
        LogoReference: null, MaxPeople: null, Avatar3d: true, IsDemo: false, CityCode: null, Contact: null, Address: null, LoginSignup: true,
        PartnerId: null, PartnerName: null, AccessUntil: null, Renewals: 0);

    public Task<Page<PlatformUserSummary>> PageAsync(PlatformUserSearch search, CancellationToken cancellationToken)
    {
        AskedUsers = search;
        return Task.FromResult(search.Page.Of<PlatformUserSummary>([], 0));
    }

    public Task<PlatformCompanyEmployeePage?> PageAsync(PlatformEmployeeSearch search, CancellationToken cancellationToken) =>
        Task.FromResult(CompanyExists ? new PlatformCompanyEmployeePage(search.TenantId, "acme", "Acme", search.Page.Of<PlatformCompanyEmployeeSummary>([], 0)) : null);

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<AccessHolder>> ChangingAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken)
    {
        AskedStatus = (tenantId.Value, [.. userIds], isActive);
        return Task.FromResult<IReadOnlyList<AccessHolder>>(userIds.Select(id => new AccessHolder(id, LeavesNoAdministrator)).ToArray());
    }

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        Task.FromResult(!LeavesNoAdministrator);

    public Task<DomainError?> NoRoomAsync(TenantId tenantId, int adding, bool told, CancellationToken cancellationToken) => Task.FromResult<DomainError?>(null);

    public Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) => Task.FromResult<IApplicationTransaction>(new Transaction(this));

    public void Queue(AuditRecord record) => Audit.Add(record);

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return Task.CompletedTask;
    }

    private sealed class Transaction(PlatformDirectoryWorld world) : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken)
        {
            world.Committed = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }
}
