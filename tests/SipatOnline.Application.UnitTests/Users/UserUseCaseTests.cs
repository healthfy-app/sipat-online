using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

public sealed class UserUseCaseTests
{
    private static readonly DateTimeOffset CurrentTime =
        new(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task ProvisionAsync_WithClientAdminAndParticipant_CreatesInCurrentTenant()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var auditTrail = new FakeAuditTrail();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, auditTrail: auditTrail);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "not-logged", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(tenantId, result.Value.TenantId);
        Assert.Equal("MAT-001", result.Value.LoginIdentifier.NormalizedValue);
        Assert.Equal("not-logged", store.LastInitialPassword);
        Assert.Equal(PlatformRoles.Participant, store.LastRole);
        Assert.Equal("identity.user.provisioned", Assert.Single(auditTrail.Records).Action);
    }

    [Fact]
    public async Task A_new_account_reaches_the_trainings_already_live_and_a_refused_one_does_not()
    {
        var tenantId = TenantId.New();
        var arrival = new FakeArrival();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, new FakeUserAccountStore(), arrival: arrival);

        var created = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);
        var refused = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-002", "Bia Lima", "password", PlatformRoles.ClientAdmin),
            CancellationToken.None);

        Assert.Equal(created.Value.Id, Assert.Single(arrival.Arrived));
        Assert.Equal("identity.role.assignment_forbidden", refused.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, refused.Error.Kind);
    }

    [Fact]
    public async Task ProvisionAsync_WithoutTenantContext_FailsBeforeAccessingStore()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(null, PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("tenant.context.required", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task ProvisionAsync_ClientAdminCannotGrantAdministrativeRole()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.ClientAdmin),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.role.assignment_forbidden", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task ProvisionAsync_UnauthorizedActorCannotCreateAccount()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.Participant, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("Mat-001", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.forbidden", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task ProvisionAsync_InvalidRequestDoesNotCallStore()
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(
            new ProvisionUserRequest("", "Ana Silva", "password", PlatformRoles.Participant),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Null(store.LastCreatedUser);
    }

    [Fact]
    public async Task RenameAsync_UserFromDifferentTenantIsNotFound()
    {
        var store = new FakeUserAccountStore();
        var user = CreateUser(TenantId.New(), "Mat-001", "Ana Silva");
        store.AddExisting(user);
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.RenameAsync(user.Id, "Maria Souza", CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("user.not_found", result.Error.Code);
        Assert.Equal("Ana Silva", user.DisplayName.Value);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_AnAdministratorIsNotTouchedByAnother()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var other = CreateUser(tenantId, "admin-2", "Bruno Lima");
        store.AddAdministrator(other);
        store.AddAdministrator(CreateUser(tenantId, "admin-3", "Carla Dias"));
        var auditTrail = new FakeAuditTrail();
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, auditTrail: auditTrail);

        var result = await service.ChangeActiveStatusAsync(other.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.forbidden", result.Error.Code);
        Assert.True(other.IsActive);
        Assert.Empty(auditTrail.Records);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_ACollaboratorIsInactivatedByTheAdministrator()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var person = CreateUser(tenantId, "mat-1", "Ana Silva");
        store.AddExisting(person);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store);

        var result = await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(person.IsActive);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_NobodyTakesTheirOwnAccessAway()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var me = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(me);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima"));
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, actorId: me.Id.Value.ToString("D"));

        var result = await service.ChangeActiveStatusAsync(me.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.self", result.Error.Code);
        Assert.True(me.IsActive);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_TheCompanyIsNeverLeftWithoutAnActiveAdministrator()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var last = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(last);
        var resting = CreateUser(tenantId, "admin-2", "Bruno Lima");
        resting.Deactivate();
        store.AddAdministrator(resting);
        store.AddExisting(CreateUser(tenantId, "mat-1", "Carla Dias"));
        var service = CreateService(tenantId, PlatformRoles.PlatformOperator, store);

        var result = await service.ChangeActiveStatusAsync(last.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.True(last.IsActive);
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_TheOperationInactivatesAnAdministratorWhenAnotherStays()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var leaving = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(leaving);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima"));
        var service = CreateService(tenantId, PlatformRoles.PlatformOperator, store);

        var result = await service.ChangeActiveStatusAsync(leaving.Id, false, CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.False(leaving.IsActive);
    }

    [Fact]
    public async Task RenameAsync_AnAdministratorCorrectsTheRecordOfAnother()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var other = CreateUser(tenantId, "admin-2", "Bruno Lima");
        store.AddAdministrator(other);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store);

        var result = await service.RenameAsync(other.Id, "Bruno Lima Neto", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Bruno Lima Neto", other.DisplayName.Value);
    }

    [Fact]
    public async Task ACoordinatorTakesCareOfTheirUnitsCollaborators()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var person = CreateUser(tenantId, "mat-1", "Ana Silva");
        store.AddExisting(person, unit);
        var service = CreateCoordinated(tenantId, store, unit);

        Assert.True((await service.RenameAsync(person.Id, "Ana Souza", CancellationToken.None)).IsSuccess);
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).IsSuccess);
        Assert.False(person.IsActive);
    }

    [Fact]
    public async Task WhoIsOfAnotherUnitOrOfNoneDoesNotExistToACoordinator()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var elsewhere = CreateUser(tenantId, "mat-1", "Ana Silva");
        var unplaced = CreateUser(tenantId, "mat-2", "Bruno Lima");
        store.AddExisting(elsewhere, Guid.NewGuid());
        store.AddExisting(unplaced);
        var service = CreateCoordinated(tenantId, store, unit);

        foreach (var person in new[] { elsewhere, unplaced })
        {
            Assert.Equal("user.not_found", (await service.RenameAsync(person.Id, "Outro Nome", CancellationToken.None)).Error.Code);
            Assert.Equal("user.not_found", (await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).Error.Code);
            Assert.True(person.IsActive);
        }
    }

    [Fact]
    public async Task ACoordinatorOnlySeesTheOnesAboveThem()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var admin = CreateUser(tenantId, "admin-1", "Ana Silva");
        var peer = CreateUser(tenantId, "mat-1", "Bruno Lima");
        store.AddAdministrator(admin, unit);
        store.AddCoordinator(peer, unit);
        var service = CreateCoordinated(tenantId, store, unit);

        foreach (var person in new[] { admin, peer })
        {
            Assert.Equal("identity.forbidden", (await service.RenameAsync(person.Id, "Outro Nome", CancellationToken.None)).Error.Code);
            Assert.Equal("identity.forbidden", (await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).Error.Code);
            Assert.True(person.IsActive);
        }
    }

    [Fact]
    public async Task EveryAccountOfTheCompanyIsListedOnlyForWhoReachesAllOfIt()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());

        var result = await CreateCoordinated(tenantId, store, unit).ListAsync(new ListUsersRequest(), CancellationToken.None);

        Assert.Equal("identity.forbidden", result.Error.Code);
    }

    [Fact]
    public async Task ACoordinatorListsThePeopleOfTheirUnitsWhateverIsAsked()
    {
        var (tenantId, unit, store) = (TenantId.New(), Guid.NewGuid(), new FakeUserAccountStore());
        var service = CreateCoordinated(tenantId, store, unit);

        await service.ListParticipantsAsync(new ListParticipantsRequest(), CancellationToken.None);
        Assert.Equal([unit], store.LastScope!.Units!);
        await service.ListParticipantsAsync(new ListParticipantsRequest(UnitId: Guid.NewGuid()), CancellationToken.None);
        Assert.Empty(store.LastScope!.Units!);
    }

    [Fact]
    public async Task RenameAsync_AnAdministratorCorrectsTheirOwnName()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var me = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(me);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, actorId: me.Id.Value.ToString("D"));

        var result = await service.RenameAsync(me.Id, "Ana Souza", CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal("Ana Souza", me.DisplayName.Value);
    }

    [Fact]
    public async Task ListAsync_ReturnsOnlyUsersFromCurrentTenant()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var tenantUser = CreateUser(tenantId, "Mat-001", "Ana Silva");
        store.AddExisting(tenantUser);
        store.AddExisting(CreateUser(TenantId.New(), "Mat-001", "Other Tenant User"));
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store);

        var result = await service.ListAsync(new ListUsersRequest(), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(1, result.Value.TotalCount);
        Assert.Equal(tenantUser.Id, Assert.Single(result.Value.Items).Id);
    }

    [Fact]
    public async Task ListAsync_RejectsUnauthorizedActor()
    {
        var service = CreateService(
            TenantId.New(),
            PlatformRoles.Participant,
            new FakeUserAccountStore());

        var result = await service.ListAsync(new ListUsersRequest(), CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.forbidden", result.Error.Code);
    }

    [Fact]
    public async Task ListAsync_RejectsInvalidPageSize()
    {
        var service = CreateService(
            TenantId.New(),
            PlatformRoles.ClientAdmin,
            new FakeUserAccountStore());

        var result = await service.ListAsync(
            new ListUsersRequest(Limit: ListUsersRequestValidator.MaximumLimit + 1),
            CancellationToken.None);

        Assert.False(result.IsSuccess);
    }

    private static UserUseCases CreateService(
        TenantId? tenantId,
        string role,
        FakeUserAccountStore store,
        FakeAuditTrail? auditTrail = null,
        string actorId = "00000000-0000-0000-0000-000000000001",
        CompanyReach? reach = null,
        FakeArrival? arrival = null)
    {
        var tenantContext = new FakeTenantContext(tenantId);
        var actor = new FakeCurrentActor(role, actorId);
        var clock = new FakeTimeProvider(CurrentTime);
        var access = new UserAccess(tenantContext, actor, reach is null ? new FakeCompanyReach(role) : new FakeCompanyReach(reach));
        var journal = new UserJournal(new FakeUnitOfWork(), auditTrail ?? new FakeAuditTrail(), tenantContext, actor, clock);
        var users = new ManagedUsers(access, store, journal);
        return new UserUseCases(
            new ListUsers(access, new ListUsersRequestValidator(), store),
            new ListParticipants(access, new ListParticipantsRequestValidator(), store),
            new ProvisionUser(access, new ProvisionUserRequestValidator(), store, journal, arrival ?? new FakeArrival(), clock),
            new RenameUser(users, journal),
            new ChangeUserStatus(users, access, new AccountAccess(store), journal));
    }

    private static UserUseCases CreateCoordinated(TenantId tenantId, FakeUserAccountStore store, Guid unit) =>
        CreateService(tenantId, PlatformRoles.Participant, store, reach: CompanyReach.Coordinator([unit]));

    /// <summary>The user use cases over the same fakes, called the way these tests read.</summary>
    private sealed class UserUseCases(
        ListUsers list,
        ListParticipants participants,
        ProvisionUser provision,
        RenameUser rename,
        ChangeUserStatus status)
    {
        public Task<Result<UserAccountPage>> ListAsync(ListUsersRequest request, CancellationToken cancellationToken) =>
            list.HandleAsync(request, cancellationToken);

        public Task<Result<ParticipantPage>> ListParticipantsAsync(ListParticipantsRequest request, CancellationToken cancellationToken) =>
            participants.HandleAsync(request, cancellationToken);

        public Task<Result<User>> ProvisionAsync(ProvisionUserRequest request, CancellationToken cancellationToken) =>
            provision.HandleAsync(request, cancellationToken);

        public Task<Result<User>> RenameAsync(UserId userId, string? displayName, CancellationToken cancellationToken) =>
            rename.HandleAsync(new RenameUserCommand(userId.Value, displayName), cancellationToken);

        public Task<Result<User>> ChangeActiveStatusAsync(UserId userId, bool isActive, CancellationToken cancellationToken) =>
            status.HandleAsync(new ChangeUserStatusCommand(userId.Value, isActive), cancellationToken);
    }

    private sealed class FakeArrival : IParticipantArrival
    {
        public List<UserId> Arrived { get; } = [];

        public Task ArrivedAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken)
        {
            Arrived.Add(userId);
            return Task.CompletedTask;
        }

        public Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken)
        {
            Arrived.AddRange(userIds);
            return Task.CompletedTask;
        }
    }

    private static User CreateUser(TenantId tenantId, string loginIdentifier, string displayName)
    {
        var result = User.Create(tenantId, loginIdentifier, displayName, CurrentTime);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    private sealed class FakeTenantContext(TenantId? tenantId) : ITenantContext
    {
        public TenantId? CurrentTenantId { get; } = tenantId;
    }

    private sealed class FakeCurrentActor(string role, string actorId) : ICurrentActor
    {
        public string? UserId { get; } = actorId;

        public bool IsInRole(string candidateRole) =>
            string.Equals(role, candidateRole, StringComparison.Ordinal);
    }

    private sealed class FakeAuditTrail : IAuditTrail
    {
        public List<AuditRecord> Records { get; } = [];

        public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Records.Add(record);
            return Task.CompletedTask;
        }
    }

    private sealed class FakeUnitOfWork : IApplicationUnitOfWork
    {
        public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IApplicationTransaction>(new FakeTransaction());
    }

    private sealed class FakeTransaction : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    private sealed class FakeTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => currentTime;
    }

    private sealed class FakeUserAccountStore : IUserAccountStore, IAccountAccessStore
    {
        private readonly List<User> users = [];
        private readonly Dictionary<UserId, AccountStanding> standings = [];

        public PeopleScope? LastScope { get; private set; }

        public User? LastCreatedUser { get; private set; }

        public string? LastInitialPassword { get; private set; }

        public string? LastRole { get; private set; }

        public Task<Result<User>> CreateAsync(
            User user,
            string initialPassword,
            string role,
            CancellationToken cancellationToken)
        {
            LastCreatedUser = user;
            LastInitialPassword = initialPassword;
            LastRole = role;
            users.Add(user);
            return Task.FromResult(Result<User>.Success(user));
        }

        public Task<User?> FindAsync(
            TenantId tenantId,
            UserId userId,
            CancellationToken cancellationToken) =>
            Task.FromResult(users.SingleOrDefault(user => user.TenantId == tenantId && user.Id == userId));

        public Task<UserAccountPage> ListAsync(
            TenantId tenantId,
            int offset,
            int limit,
            CancellationToken cancellationToken)
        {
            var matchingUsers = users
                .Where(user => user.TenantId == tenantId)
                .OrderBy(user => user.DisplayName.Value, StringComparer.Ordinal)
                .ThenBy(user => user.Id.Value)
                .ToArray();
            var page = matchingUsers
                .Skip(offset)
                .Take(limit)
                .ToArray();
            return Task.FromResult(new UserAccountPage(page, offset, limit, matchingUsers.Length));
        }

        public Task<UserAccountPage> ListParticipantsAsync(
            TenantId tenantId,
            int offset,
            int limit,
            PeopleScope scope,
            CancellationToken cancellationToken)
        {
            LastScope = scope;
            return ListAsync(tenantId, offset, limit, cancellationToken);
        }

        public Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(Result<User>.Success(user));

        public void AddExisting(User user, Guid? unit = null) => Add(user, CompanyLevel.Collaborator, unit);

        public void AddAdministrator(User user, Guid? unit = null) => Add(user, CompanyLevel.Administrator, unit);

        public void AddCoordinator(User user, Guid? unit = null) => Add(user, CompanyLevel.Coordinator, unit);

        public Task<AccountStanding?> StandingAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) =>
            Task.FromResult(users.Any(user => user.Id == userId && user.TenantId == tenantId) ? standings.GetValueOrDefault(userId) : null);

        public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IReadOnlyList<AccessHolder>> ChangingAsync(
            TenantId tenantId,
            IReadOnlyCollection<Guid> userIds,
            bool isActive,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<AccessHolder>>(users
                .Where(user => user.TenantId == tenantId && userIds.Contains(user.Id.Value) && user.IsActive != isActive)
                .Select(user => new AccessHolder(user.Id.Value, Administers(user)))
                .ToArray());

        public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
            Task.FromResult(users.Any(user => user.TenantId == tenantId && user.IsActive && !leaving.Contains(user.Id.Value) && Administers(user)));

        public Task<DomainError?> NoRoomAsync(TenantId tenantId, int adding, bool told, CancellationToken cancellationToken) =>
            Task.FromResult<DomainError?>(null);

        // the use case changes the account it returns; the store only writes it
        public Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task RevokeCoordinationAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        private bool Administers(User user) => standings.GetValueOrDefault(user.Id)?.Level == CompanyLevel.Administrator;

        private void Add(User user, CompanyLevel level, Guid? unit)
        {
            users.Add(user);
            standings[user.Id] = new AccountStanding(level, unit);
        }
    }
}
