using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// The account use cases over accounts and credentials kept in memory.
/// </summary>
public abstract class CompanyAccountScene
{
    protected static readonly Guid Unit = Guid.NewGuid();

    /// <summary>One company, whoever asks with the reach given, and the stores the use cases write to.</summary>
    private protected sealed class World : ICompanyPeopleStore, IAccountAccessStore, IAdministrationGuard, IApplicationUnitOfWork, IApplicationTransaction, ITenantContext, ICurrentActor, IAuditTrail
    {
        private readonly TenantId tenant = TenantId.New();
        private readonly List<PersonStanding> people = [];
        private readonly List<AuditRecord> audit = [];

        public World(CompanyReach reach)
        {
            var access = new CompanyPeopleAccess(new UserAccess(this, this, new FakeCompanyReach(reach)), this);
            var (audited, lines) = (new AuditedChange(this, this), new AuditLines(this, this, TimeProvider.System));
            Promote = new PromoteToAdministrator(access, this, Accounts, Coordination, audited, lines);
            Remove = new RemoveAdministrator(access, this, Accounts, audited, lines);
            Delete = new DeleteUsers(access, this, this, new AccountAccess(this, this, Coordination, new FakeArrival()), audited, lines);
            ChangeLogin = new ChangeEmployeeLogin(access, Credentials, audited, lines);
            ResetPassword = new ResetEmployeePassword(access, Credentials, audited, lines);
        }

        public Guid Me { get; } = Guid.NewGuid();
        public bool OthersAdminister { get; init; } = true;
        public bool Committed { get; private set; }
        public bool Locked { get; private set; }
        public IReadOnlyList<AuditRecord> Audit => audit;
        public FakeAccounts Accounts { get; } = new();
        public FakeCoordination Coordination { get; } = new();
        public FakeCredentials Credentials { get; } = new();
        public PromoteToAdministrator Promote { get; }
        public RemoveAdministrator Remove { get; }
        public DeleteUsers Delete { get; }
        public ChangeEmployeeLogin ChangeLogin { get; }
        public ResetEmployeePassword ResetPassword { get; }

        public TenantId? CurrentTenantId => tenant;
        public string? UserId => Me.ToString();

        public Guid Add(CompanyLevel level, Guid? id = null, Guid? unit = null, bool isActive = true, string login = "Mat-000")
        {
            var person = new PersonStanding(tenant, id ?? Guid.NewGuid(), "Pessoa", unit, level, isActive, login, login.ToUpperInvariant());
            people.Add(person);
            if (level == CompanyLevel.Administrator) Accounts.Administrators.Add(person.Id);
            return person.Id;
        }

        public bool IsInRole(string role) => false;

        public Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(people.SingleOrDefault(person => person.Id == userId));

        public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PersonStanding>>(people.Where(person => userIds.Contains(person.Id)).ToArray());

        public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken)
        {
            Locked = true;
            return Task.CompletedTask;
        }

        public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
            Task.FromResult(OthersAdminister);

        public Task<IReadOnlyList<AccessHolder>> ChangingAsync(
            TenantId tenantId,
            IReadOnlyCollection<Guid> userIds,
            bool isActive,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AccessHolder>>(people
                .Where(person => userIds.Contains(person.Id) && person.IsActive != isActive)
                .Select(person => new AccessHolder(person.Id, person.Level == CompanyLevel.Administrator))
                .ToArray());

        public Task<DomainError?> NoRoomAsync(TenantId tenantId, int adding, bool told, CancellationToken cancellationToken) =>
            Task.FromResult<DomainError?>(null);

        public Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken)
        {
            if (!isActive) Accounts.Deactivated.AddRange(userIds);
            return Task.CompletedTask;
        }

        public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IApplicationTransaction>(this);

        public Task CommitAsync(CancellationToken cancellationToken)
        {
            Committed = true;
            return Task.CompletedTask;
        }

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;

        public void Queue(AuditRecord record) => audit.Add(record);

        public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Queue(record);
            return Task.CompletedTask;
        }
    }

    protected sealed class FakeAccounts : ICompanyAccountStore
    {
        public HashSet<Guid> Administrators { get; } = [];
        public List<Guid> Given { get; } = [];
        public List<Guid> Taken { get; } = [];
        public List<Guid> Deactivated { get; } = [];

        public Task<bool> IsAdministratorAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Administrators.Contains(userId));

        public Task<Result<Done>> GiveAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            Given.Add(userId);
            return Task.FromResult(Done.Success);
        }

        public Task<Result<Done>> TakeAdministrationAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            Taken.Add(userId);
            return Task.FromResult(Done.Success);
        }
    }

    protected sealed class FakeCredentials : ICredentialStore
    {
        public bool Taken { get; set; }
        public List<string> Logins { get; } = [];
        public List<Guid> Unlocked { get; } = [];
        public DomainError? SessionsRefusal { get; set; }

        public Task<Result<Done>> ChangeLoginAsync(TenantId tenantId, Guid userId, LoginIdentifier login, CancellationToken cancellationToken)
        {
            Logins.Add(login.Value);
            return Task.FromResult(Taken ? IdentityErrors.DuplicateLogin : Done.Success);
        }

        public Task<Result<Done>> ResetPasswordAsync(TenantId tenantId, Guid userId, string newPassword, CancellationToken cancellationToken) =>
            Task.FromResult(Done.Success);

        public Task<Result<Done>> EndSessionsAndUnlockAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            Unlocked.Add(userId);
            return Task.FromResult(SessionsRefusal is { } refusal ? refusal : Done.Success);
        }
    }
}
