using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>
/// The user use cases over accounts, audit and unit of work kept in memory, as the user tests share them.
/// </summary>
public abstract class UserUseCaseScene
{
    protected static readonly DateTimeOffset CurrentTime =
        new(2026, 10, 21, 12, 0, 0, TimeSpan.Zero);

    private protected static UserUseCases CreateService(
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
            new ChangeUserStatus(people, store, new AccountAccess(store, store, new FakeCoordination(), arrival), audited, lines));
    }

    /// <summary>The user use cases over the same fakes, called the way these tests read.</summary>
    protected sealed class UserUseCases(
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

    protected static User CreateUser(TenantId tenantId, string loginIdentifier, string displayName, bool isActive = true)
    {
        var result = User.Reconstitute(UserId.New(), tenantId, loginIdentifier, displayName, CurrentTime, isActive);
        Assert.True(result.IsSuccess);
        return result.Value;
    }

    protected sealed class FakeTenantContext(TenantId? tenantId) : ITenantContext
    {
        public TenantId? CurrentTenantId { get; } = tenantId;
    }

    protected sealed class FakeCurrentActor(string role, string actorId) : ICurrentActor
    {
        public string? UserId { get; } = actorId;

        public bool IsInRole(string candidateRole) =>
            string.Equals(role, candidateRole, StringComparison.Ordinal);
    }

    protected sealed class FakeAuditTrail : IAuditTrail
    {
        public List<AuditRecord> Records { get; } = [];

        public void Queue(AuditRecord record) => Records.Add(record);

        public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            Queue(record);
            return Task.CompletedTask;
        }
    }

    protected sealed class FakeUnitOfWork : IApplicationUnitOfWork
    {
        public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IApplicationTransaction>(new FakeTransaction());
    }

    protected sealed class FakeTransaction : IApplicationTransaction
    {
        public Task CommitAsync(CancellationToken cancellationToken) => Task.CompletedTask;

        public ValueTask DisposeAsync() => ValueTask.CompletedTask;
    }

    protected sealed class FakeTimeProvider(DateTimeOffset currentTime) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => currentTime;
    }

    protected sealed class FakeUserAccountStore : IUserAccountStore, IAccountAccessStore, IAdministrationGuard, ICompanyPeopleStore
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
