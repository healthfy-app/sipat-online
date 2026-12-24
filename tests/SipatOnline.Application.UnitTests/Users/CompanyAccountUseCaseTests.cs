using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Credentials;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>What changes an account beyond its name: the administrator's profile, the access, the login and the password.</summary>
public sealed class CompanyAccountUseCaseTests
{
    private static readonly Guid Unit = Guid.NewGuid();

    [Fact]
    public async Task Only_the_operation_makes_an_administrator()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.Equal("identity.role.assignment_forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Accounts.Given);
    }

    [Fact]
    public async Task An_inactive_person_is_not_made_administrator()
    {
        var world = new World(CompanyReach.Operation);
        var person = world.Add(CompanyLevel.Collaborator, isActive: false);

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.Equal("identity.admin.inactive", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Accounts.Given);
    }

    [Fact]
    public async Task Whoever_becomes_administrator_stops_coordinating()
    {
        var world = new World(CompanyReach.Operation);
        var person = world.Add(CompanyLevel.Coordinator);
        world.Coordination.Links.Add(new CoordinationLink(person, Unit));

        var result = await world.Promote.HandleAsync(new PromoteToAdministratorCommand(person), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([new CoordinationLink(person, Unit)], world.Coordination.Taken);
        Assert.Equal([person], world.Accounts.Given);
        Assert.Equal(
            [(UserAuditActions.LevelGiven, $"{person:D}"), (UserAuditActions.CoordinationRemoved, $"{person:D}:{Unit:D}")],
            world.Audit.Select(record => (record.Action, record.SubjectId)));
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task The_last_administrator_stays()
    {
        var world = new World(CompanyReach.Operation) { OthersAdminister = false };
        var administrator = world.Add(CompanyLevel.Administrator);

        var result = await world.Remove.HandleAsync(new RemoveAdministratorCommand(administrator), CancellationToken.None);

        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Accounts.Taken);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task Taking_people_out_keeps_whoever_is_above_with_the_reason()
    {
        var world = new World(CompanyReach.Administrator);
        var me = world.Add(CompanyLevel.Administrator, id: world.Me);
        var other = world.Add(CompanyLevel.Administrator);
        var collaborator = world.Add(CompanyLevel.Collaborator);

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand([me, other, collaborator, Guid.NewGuid()]),
            CancellationToken.None);

        Assert.Equal(1, result.Value.Deleted);
        Assert.Equal(
            [(me, IdentityErrors.KeptOwnAccount), (other, IdentityErrors.KeptAdministrator)],
            result.Value.Kept.Select(kept => (kept.Id, kept.Reason)));
        Assert.Equal([collaborator], world.Accounts.Deactivated);
        Assert.Equal(UserAuditActions.Deleted, Assert.Single(world.Audit).Action);
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task A_coordinator_takes_out_only_the_collaborators_of_their_units()
    {
        var world = new World(CompanyReach.Coordinator([Unit]));
        var mine = world.Add(CompanyLevel.Collaborator, unit: Unit);
        var otherCoordinator = world.Add(CompanyLevel.Coordinator, unit: Unit);
        var elsewhere = world.Add(CompanyLevel.Collaborator, unit: Guid.NewGuid());

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand([mine, otherCoordinator, elsewhere]),
            CancellationToken.None);

        Assert.Equal([mine], world.Accounts.Deactivated);
        Assert.Equal(IdentityErrors.KeptCoordinator, Assert.Single(result.Value.Kept, kept => kept.Id == otherCoordinator).Reason);
        Assert.DoesNotContain(result.Value.Kept, kept => kept.Id == elsewhere);
    }

    [Fact]
    public async Task Nobody_takes_out_more_people_than_the_limit()
    {
        var world = new World(CompanyReach.Administrator);

        var result = await world.Delete.HandleAsync(
            new DeleteUsersCommand(Enumerable.Range(0, DeleteUsers.MaximumDeletion + 1).Select(_ => Guid.NewGuid()).ToArray()),
            CancellationToken.None);

        Assert.Equal("identity.users.deletion_size", result.Error.Code);
        Assert.False(world.Locked);
    }

    [Fact]
    public async Task The_same_login_again_changes_nothing()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, login: "Mat-001");

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(person, "mat-001"), CancellationToken.None);

        Assert.Equal("Mat-001", result.Value);
        Assert.Empty(world.Credentials.Logins);
        Assert.Empty(world.Audit);
    }

    [Fact]
    public async Task A_login_another_account_has_is_a_conflict()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator, login: "Mat-001");
        world.Credentials.Taken = true;

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(person, "Mat-002"), CancellationToken.None);

        Assert.Equal("identity.login_identifier.duplicate", result.Error.Code);
        Assert.Equal(ErrorKind.Conflict, result.Error.Kind);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task A_new_password_ends_the_old_sessions()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var result = await world.ResetPassword.HandleAsync(new ResetEmployeePasswordCommand(person, "Nova-Senha-1"), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal([person], world.Credentials.Unlocked);
        Assert.Equal(UserAuditActions.PasswordReset, Assert.Single(world.Audit).Action);
        Assert.True(world.Committed);
    }

    [Fact]
    public async Task A_new_password_is_not_kept_when_the_old_sessions_could_not_be_ended()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);
        world.Credentials.SessionsRefusal = IdentityErrors.UpdateFailed;

        var result = await world.ResetPassword.HandleAsync(new ResetEmployeePasswordCommand(person, "Nova-Senha-1"), CancellationToken.None);

        Assert.Equal(IdentityErrors.UpdateFailed, result.Error);
        Assert.Empty(world.Audit);
        Assert.False(world.Committed);
    }

    [Fact]
    public async Task An_administrator_does_not_change_the_login_of_another()
    {
        var world = new World(CompanyReach.Administrator);
        var other = world.Add(CompanyLevel.Administrator);

        var result = await world.ChangeLogin.HandleAsync(new ChangeEmployeeLoginCommand(other, "Mat-009"), CancellationToken.None);

        Assert.Equal("identity.account.administrator", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Credentials.Logins);
    }

    /// <summary>One company, whoever asks with the reach given, and the stores the use cases write to.</summary>
    private sealed class World : ICompanyPeopleStore, IAccountAccessStore, IApplicationUnitOfWork, IApplicationTransaction, ITenantContext, ICurrentActor, IAuditTrail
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
            Delete = new DeleteUsers(access, this, new AccountAccess(this, Coordination, new FakeArrival()), audited, lines);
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

    private sealed class FakeAccounts : ICompanyAccountStore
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

    private sealed class FakeCredentials : ICredentialStore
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
