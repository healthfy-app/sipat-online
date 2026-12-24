using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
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

        Assert.Equal([created.Value.Id], Assert.Single(arrival.Told));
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
        Assert.Equal("identity.users.create_forbidden", result.Error.Code);
        Assert.Null(store.LastCreatedUser);
    }

    [Theory]
    [InlineData("", "Ana Silva", "password", PlatformRoles.Participant, "O login é obrigatório.")]
    [InlineData("Mat-001", " ", "password", PlatformRoles.Participant, "O nome de exibição é obrigatório.")]
    [InlineData("Mat-001", "Ana Silva", " ", PlatformRoles.Participant, "Informe a senha inicial.")]
    [InlineData("Mat-001", "Ana Silva", "password", "Diretor", "O perfil informado não é válido.")]
    public async Task ProvisionAsync_WhatIsMissingIsToldInPortugueseBeforeTheStore(
        string login, string name, string password, string role, string message)
    {
        var store = new FakeUserAccountStore();
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, store);

        var result = await service.ProvisionAsync(new ProvisionUserRequest(login, name, password, role), CancellationToken.None);

        Assert.Equal(message, result.Error.Message);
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
        Assert.Equal("identity.account.administrator", result.Error.Code);
        Assert.True(store.IsActive(other));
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
        Assert.False(store.IsActive(person));
    }

    [Fact]
    public async Task WhoComesBackReachesTheTrainingsAlreadyLiveOnce_AndANewNameDoesNot()
    {
        var (tenantId, store, arrival) = (TenantId.New(), new FakeUserAccountStore(), new FakeArrival());
        var person = CreateUser(tenantId, "mat-1", "Ana Silva", isActive: false);
        store.AddExisting(person);
        var service = CreateService(tenantId, PlatformRoles.ClientAdmin, store, arrival: arrival);

        var back = await service.ChangeActiveStatusAsync(person.Id, true, CancellationToken.None);

        Assert.True(back.Value.IsActive);
        Assert.Equal([person.Id], Assert.Single(arrival.Told));

        // already back, renamed, taken out: none of it is an arrival
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, true, CancellationToken.None)).IsSuccess);
        Assert.True((await service.RenameAsync(person.Id, "Ana Souza", CancellationToken.None)).IsSuccess);
        Assert.True((await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).IsSuccess);
        Assert.Single(arrival.Told);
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
        Assert.True(store.IsActive(me));
    }

    [Fact]
    public async Task ChangeActiveStatusAsync_TheCompanyIsNeverLeftWithoutAnActiveAdministrator()
    {
        var tenantId = TenantId.New();
        var store = new FakeUserAccountStore();
        var last = CreateUser(tenantId, "admin-1", "Ana Silva");
        store.AddAdministrator(last);
        store.AddAdministrator(CreateUser(tenantId, "admin-2", "Bruno Lima", isActive: false));
        store.AddExisting(CreateUser(tenantId, "mat-1", "Carla Dias"));
        var service = CreateService(tenantId, PlatformRoles.PlatformOperator, store);

        var result = await service.ChangeActiveStatusAsync(last.Id, false, CancellationToken.None);

        Assert.False(result.IsSuccess);
        Assert.Equal("identity.admin.last", result.Error.Code);
        Assert.True(store.IsActive(last));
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
        Assert.False(store.IsActive(leaving));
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
        Assert.False(store.IsActive(person));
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
            Assert.True(store.IsActive(person));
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

        foreach (var (person, code) in new[] { (admin, "identity.account.administrator"), (peer, "identity.account.coordinator") })
        {
            Assert.Equal(code, (await service.RenameAsync(person.Id, "Outro Nome", CancellationToken.None)).Error.Code);
            Assert.Equal(code, (await service.ChangeActiveStatusAsync(person.Id, false, CancellationToken.None)).Error.Code);
            Assert.True(store.IsActive(person));
        }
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
    public async Task WhoManagesNobodyIsNotGivenTheList()
    {
        var service = CreateService(TenantId.New(), PlatformRoles.Participant, new FakeUserAccountStore());

        var result = await service.ListParticipantsAsync(new ListParticipantsRequest(), CancellationToken.None);

        Assert.Equal("identity.participants.forbidden", result.Error.Code);
    }

    [Fact]
    public async Task APageLargerThanTheListGivesIsRefused()
    {
        var service = CreateService(TenantId.New(), PlatformRoles.ClientAdmin, new FakeUserAccountStore());

        var result = await service.ListParticipantsAsync(
            new ListParticipantsRequest(Limit: ListParticipants.MaximumLimit + 1), CancellationToken.None);

        Assert.Equal("identity.invalid_page", result.Error.Code);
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
        auditTrail ??= new FakeAuditTrail();
        arrival ??= new FakeArrival();
        var people = new CompanyPeopleAccess(access, store);
        var (audited, lines) = (new AuditedChange(new FakeUnitOfWork(), auditTrail), new AuditLines(actor, tenantContext, clock));
        return new UserUseCases(
            new ListParticipants(access, store),
            new ProvisionUser(access, new AccountProvisioning(store, arrival, audited, lines, clock)),
            new RenameUser(people, store, audited, lines),
            new ChangeUserStatus(people, store, new AccountAccess(store, new FakeCoordination(), arrival), audited, lines));
    }

    private static UserUseCases CreateCoordinated(TenantId tenantId, FakeUserAccountStore store, Guid unit) =>
        CreateService(tenantId, PlatformRoles.Participant, store, reach: CompanyReach.Coordinator([unit]));

    /// <summary>The user use cases over the same fakes, called the way these tests read.</summary>
    private sealed class UserUseCases(
        ListParticipants participants,
        ProvisionUser provision,
        RenameUser rename,
        ChangeUserStatus status)
    {
        public Task<Result<Page<Participant>>> ListParticipantsAsync(ListParticipantsRequest request, CancellationToken cancellationToken) =>
            participants.HandleAsync(request, cancellationToken);

        public Task<Result<User>> ProvisionAsync(ProvisionUserRequest request, CancellationToken cancellationToken) =>
            provision.HandleAsync(request, cancellationToken);

        public Task<Result<User>> RenameAsync(UserId userId, string? displayName, CancellationToken cancellationToken) =>
            rename.HandleAsync(new RenameUserCommand(userId.Value, displayName), cancellationToken);

        public Task<Result<User>> ChangeActiveStatusAsync(UserId userId, bool isActive, CancellationToken cancellationToken) =>
            status.HandleAsync(new ChangeUserStatusCommand(userId.Value, isActive), cancellationToken);
    }

    private static User CreateUser(TenantId tenantId, string loginIdentifier, string displayName, bool isActive = true)
    {
        var result = User.Reconstitute(UserId.New(), tenantId, loginIdentifier, displayName, CurrentTime, isActive);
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

        public void Queue(AuditRecord record) => Records.Add(record);

        public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Queue(record);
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

    private sealed class FakeUserAccountStore : IUserAccountStore, IAccountAccessStore, ICompanyPeopleStore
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

        public Task<Page<ListedAccount>> ListParticipantsAsync(
            TenantId tenantId,
            PageRequest page,
            PeopleScope scope,
            CancellationToken cancellationToken)
        {
            LastScope = scope;
            var matchingUsers = users
                .Where(user => user.TenantId == tenantId)
                .OrderBy(user => user.DisplayName.Value, StringComparer.Ordinal)
                .ThenBy(user => user.Id.Value)
                .ToArray();
            return Task.FromResult(page.Of(
                matchingUsers.Skip(page.Offset).Take(page.Limit).Select(user => new ListedAccount(user, standings[user.Id])).ToArray(),
                matchingUsers.Length));
        }

        public Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken) =>
            Task.FromResult(Result<User>.Success(user));

        public void AddExisting(User user, Guid? unit = null) => Add(user, CompanyLevel.Collaborator, unit);

        public void AddAdministrator(User user, Guid? unit = null) => Add(user, CompanyLevel.Administrator, unit);

        public void AddCoordinator(User user, Guid? unit = null) => Add(user, CompanyLevel.Coordinator, unit);

        public bool IsActive(User user) => users.Single(kept => kept.Id == user.Id).IsActive;

        public async Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            (await FindManyAsync(tenantId, [userId], cancellationToken)).SingleOrDefault();

        public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PersonStanding>>(users
                .Where(user => user.TenantId == tenantId && userIds.Contains(user.Id.Value))
                .Select(user => new PersonStanding(tenantId, user.Id.Value, user.DisplayName.Value, standings[user.Id].UnitId, standings[user.Id].Level,
                    user.IsActive, user.LoginIdentifier.Value, user.LoginIdentifier.NormalizedValue))
                .ToArray());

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

        public Task SetActiveAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, bool isActive, CancellationToken cancellationToken)
        {
            for (var i = 0; i < users.Count; i++)
            {
                if (!userIds.Contains(users[i].Id.Value)) continue;
                users[i] = User.Reconstitute(users[i].Id, tenantId, users[i].LoginIdentifier.Value, users[i].DisplayName.Value, users[i].CreatedAt, isActive).Value;
            }

            return Task.CompletedTask;
        }

        private bool Administers(User user) => standings.GetValueOrDefault(user.Id)?.Level == CompanyLevel.Administrator;

        private void Add(User user, CompanyLevel level, Guid? unit)
        {
            users.Add(user);
            standings[user.Id] = new AccountStanding(level, unit);
        }
    }
}
