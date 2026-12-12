using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Users;

/// <summary>Who coordinates which unit: one person at a time, many at once, and the team page.</summary>
public sealed class CoordinationUseCaseTests
{
    private static readonly Guid UnitA = Guid.NewGuid();
    private static readonly Guid UnitB = Guid.NewGuid();
    private static readonly Guid PutAway = Guid.NewGuid();

    [Fact]
    public async Task Only_whoever_administrates_the_whole_company_gives_units()
    {
        var world = new World(CompanyReach.Coordinator([UnitA]));
        var person = world.Add(CompanyLevel.Collaborator, unit: UnitA);

        var result = await world.Set.HandleAsync(new SetCoordinationCommand(person, [UnitA]), CancellationToken.None);

        Assert.Equal("identity.forbidden", result.Error.Code);
        Assert.Equal(ErrorKind.Forbidden, result.Error.Kind);
        Assert.Empty(world.Given);
    }

    [Fact]
    public async Task Nobody_without_access_and_no_administrator_gets_a_unit()
    {
        var world = new World(CompanyReach.Administrator);
        var inactive = world.Add(CompanyLevel.Collaborator, isActive: false);
        var administrator = world.Add(CompanyLevel.Administrator);

        var first = await world.Set.HandleAsync(new SetCoordinationCommand(inactive, [UnitA]), CancellationToken.None);
        var second = await world.Set.HandleAsync(new SetCoordinationCommand(administrator, [UnitA]), CancellationToken.None);

        Assert.Equal(IdentityErrors.CoordinatorInactive, first.Error);
        Assert.Equal(IdentityErrors.CoordinatorAdministrator, second.Error);
        Assert.Equal(ErrorKind.Conflict, first.Error.Kind);
        Assert.Empty(world.Given);
    }

    [Fact]
    public async Task A_unit_put_away_is_not_given_but_one_already_coordinated_stays()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Coordinator);
        world.Coordinates(person, PutAway);

        var refused = await world.Set.HandleAsync(new SetCoordinationCommand(person, [PutAway, Guid.NewGuid()]), CancellationToken.None);
        var kept = await world.Set.HandleAsync(new SetCoordinationCommand(person, [PutAway, UnitB]), CancellationToken.None);

        Assert.Equal(IdentityErrors.UnitNotListed, refused.Error);
        Assert.True(kept.IsSuccess);
        Assert.Equal([(person, UnitB)], world.Given);
        Assert.Empty(world.Taken);
        Assert.Equal(UserAuditActions.CoordinationGiven, Assert.Single(world.Audit).Action);
    }

    [Fact]
    public async Task Taking_every_unit_ends_the_sessions_and_writes_each_one_down()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Coordinator);
        world.Coordinates(person, UnitA);
        world.Coordinates(person, UnitB);

        var result = await world.Set.HandleAsync(new SetCoordinationCommand(person, null), CancellationToken.None);

        Assert.True(result.IsSuccess);
        Assert.Equal(new[] { (person, UnitA), (person, UnitB) }.Order(), world.Taken.Order());
        Assert.Equal([person], world.SessionsEnded);
        Assert.All(world.Audit, record => Assert.Equal(UserAuditActions.CoordinationRemoved, record.Action));
        Assert.Equal(new[] { $"{person:D}:{UnitA:D}", $"{person:D}:{UnitB:D}" }.Order(), world.Audit.Select(record => record.SubjectId).Order());
        Assert.True(world.Saved);
    }

    [Fact]
    public async Task Giving_each_one_their_own_unit_leaves_out_who_cannot_with_the_reason()
    {
        var world = new World(CompanyReach.Administrator);
        var administrator = world.Add(CompanyLevel.Administrator, unit: UnitA);
        var inactive = world.Add(CompanyLevel.Collaborator, unit: UnitA, isActive: false);
        var unplaced = world.Add(CompanyLevel.Collaborator);
        var awayUnit = world.Add(CompanyLevel.Collaborator, unit: PutAway);
        var ready = world.Add(CompanyLevel.Collaborator, unit: UnitB);

        var result = await world.Delegate.HandleAsync(
            new DelegationRequest([administrator, inactive, unplaced, awayUnit, ready], null, Own: true),
            CancellationToken.None);

        Assert.Equal(1, result.Value.Delegated);
        Assert.Equal(
            [
                (administrator, IdentityErrors.KeptWholeCompany),
                (inactive, IdentityErrors.KeptWithoutAccess),
                (unplaced, IdentityErrors.KeptWithoutUnit),
                (awayUnit, IdentityErrors.KeptWithoutUnit)
            ],
            result.Value.Kept.Select(kept => (kept.Id, kept.Reason)));
        Assert.Equal([(ready, UnitB)], world.Given);
    }

    [Fact]
    public async Task Giving_units_to_many_adds_only_what_each_one_does_not_have()
    {
        var world = new World(CompanyReach.Operation);
        var first = world.Add(CompanyLevel.Coordinator);
        var second = world.Add(CompanyLevel.Collaborator);
        world.Coordinates(first, UnitA);

        var result = await world.Delegate.HandleAsync(new DelegationRequest([first, second, first], [UnitA, UnitB]), CancellationToken.None);

        Assert.Equal(2, result.Value.Delegated);
        Assert.Equal(new[] { (first, UnitB), (second, UnitA), (second, UnitB) }.Order(), world.Given.Order());
        Assert.Equal(3, world.Audit.Count);
        Assert.True(world.Saved);
    }

    [Fact]
    public async Task Units_go_to_one_person_at_least_and_to_the_limit_at_most()
    {
        var world = new World(CompanyReach.Administrator);

        var none = await world.Delegate.HandleAsync(new DelegationRequest([], [UnitA]), CancellationToken.None);
        var many = await world.Delegate.HandleAsync(
            new DelegationRequest(Enumerable.Range(0, DelegateCoordination.MaximumPeople + 1).Select(_ => Guid.NewGuid()).ToArray(), [UnitA]),
            CancellationToken.None);

        Assert.Equal(IdentityErrors.DelegationSize, none.Error);
        Assert.Equal(IdentityErrors.DelegationSize, many.Error);
    }

    [Fact]
    public async Task Units_given_to_many_must_be_in_use()
    {
        var world = new World(CompanyReach.Administrator);
        var person = world.Add(CompanyLevel.Collaborator);

        var noUnits = await world.Delegate.HandleAsync(new DelegationRequest([person], []), CancellationToken.None);
        var awayUnit = await world.Delegate.HandleAsync(new DelegationRequest([person], [UnitA, PutAway]), CancellationToken.None);

        Assert.Equal(IdentityErrors.UnitsRequired, noUnits.Error);
        Assert.Equal(IdentityErrors.UnitsRequired, awayUnit.Error);
        Assert.Empty(world.Given);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task The_team_says_whether_whoever_asks_chooses_the_administrators(bool operation)
    {
        var world = new World(operation ? CompanyReach.Operation : CompanyReach.Administrator);

        var result = await world.Team.HandleAsync(new GetCompanyTeamQuery(), CancellationToken.None);

        Assert.Equal(operation, result.Value.Appoints);
    }

    /// <summary>One company with units A and B in use and one put away, and whoever asks with the reach given.</summary>
    private sealed class World : ICompanyPeopleStore, ICoordinationStore, ICompanyTeamQueries, ITenantContext, ICurrentActor, IAuditTrail,
        IApplicationUnitOfWork
    {
        private readonly TenantId tenant = TenantId.New();
        private readonly List<PersonStanding> people = [];
        private readonly HashSet<(Guid UserId, Guid UnitId)> links = [];
        private readonly List<AuditRecord> audit = [];

        public World(CompanyReach reach)
        {
            var access = new CompanyPeopleAccess(new UserAccess(this, this, new FakeCompanyReach(reach)), this);
            var journal = new UserJournal(this, this, this, this, TimeProvider.System);
            Set = new SetCoordination(access, this, journal);
            Delegate = new DelegateCoordination(access, this, this, journal);
            Team = new GetCompanyTeam(access, this);
        }

        public SetCoordination Set { get; }
        public DelegateCoordination Delegate { get; }
        public GetCompanyTeam Team { get; }
        public List<(Guid UserId, Guid UnitId)> Given { get; } = [];
        public List<(Guid UserId, Guid UnitId)> Taken { get; } = [];
        public List<Guid> SessionsEnded { get; } = [];
        public bool Saved { get; private set; }
        public IReadOnlyList<AuditRecord> Audit => audit;

        public TenantId? CurrentTenantId => tenant;
        public string? UserId { get; } = Guid.NewGuid().ToString();

        public Guid Add(CompanyLevel level, Guid? unit = null, bool isActive = true)
        {
            var person = new PersonStanding(tenant, Guid.NewGuid(), "Pessoa", unit, level, isActive, "Mat-000", "MAT-000");
            people.Add(person);
            return person.Id;
        }

        public void Coordinates(Guid userId, Guid unitId) => links.Add((userId, unitId));

        public bool IsInRole(string role) => false;

        public Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(people.SingleOrDefault(person => person.Id == userId));

        public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<PersonStanding>>(people.Where(person => userIds.Contains(person.Id)).ToArray());

        public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
            Task.FromResult(true);

        public Task<IReadOnlyList<Guid>> CoordinatedAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<Guid>>(links.Where(link => link.UserId == userId).Select(link => link.UnitId).ToArray());

        public Task<IReadOnlySet<Guid>> ActiveUnitsAsync(TenantId tenantId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<Guid>>(new HashSet<Guid> { UnitA, UnitB });

        public Task<IReadOnlySet<(Guid UserId, Guid UnitId)>> LinksAsync(
            TenantId tenantId,
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlySet<(Guid UserId, Guid UnitId)>>(links.Where(link => userIds.Contains(link.UserId)).ToHashSet());

        public void Give(TenantId tenantId, Guid userId, Guid unitId, Guid? givenBy) => Given.Add((userId, unitId));

        public Task TakeAsync(TenantId tenantId, Guid userId, IReadOnlyCollection<Guid> unitIds, CancellationToken cancellationToken)
        {
            Taken.AddRange(unitIds.Select(unit => (userId, unit)));
            return Task.CompletedTask;
        }

        public Task EndSessionsAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken)
        {
            SessionsEnded.Add(userId);
            return Task.CompletedTask;
        }

        public Task SaveAsync(CancellationToken cancellationToken)
        {
            Saved = true;
            return Task.CompletedTask;
        }

        public Task<IReadOnlyList<CoordinatedUnit>> UnitsOfAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CoordinatedUnit>>([]);

        public Task<CompanyTeam> TeamAsync(TenantId tenantId, CancellationToken cancellationToken) =>
            Task.FromResult(new CompanyTeam([], [], [], Appoints: false));

        public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
        {
            audit.Add(record);
            return Task.CompletedTask;
        }

        public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
            throw new InvalidOperationException("Coordination saves without a transaction of its own.");
    }
}
