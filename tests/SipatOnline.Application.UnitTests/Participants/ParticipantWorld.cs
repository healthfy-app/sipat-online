using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Application.UnitTests.Participants;

/// <summary>
/// One company and whoever asks with the reach given: its people, the units and sectors it lists, and what the use cases
/// changed, wrote down, saved and asked of the trainings and of the coordination, in the order they did it.
/// </summary>
internal sealed class ParticipantWorld : ITenantContext, ICurrentActor, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction,
    ICompanyPeopleStore, IParticipantProfileQueries, IPlacementSync
{
    private readonly List<AuditRecord> audit = [];

    public ParticipantWorld(CompanyReach reach, bool inACompany = true)
    {
        CurrentTenantId = inACompany ? TenantId.New() : null;
        var access = new UserAccess(this, this, new FakeCompanyReach(reach));
        var people = new CompanyPeopleAccess(access, this);
        var (audited, lines) = (new AuditedChange(this, this), new AuditLines(this, this, TimeProvider.System));
        Records = new RecordStore(this);
        List = new ListParticipantProfiles(access, this);
        Change = new ChangeParticipantProfile(people, Records, this, this, audited, lines);
        Place = new ChangeParticipantsPlacement(people, Records, this, this, audited, lines);
    }

    public TenantId? CurrentTenantId { get; }
    public Guid Me { get; } = Guid.NewGuid();
    public string? UserId => Me.ToString();
    public List<Person> People { get; } = [];
    public HashSet<Guid> Units { get; } = [];
    public HashSet<Guid> Sectors { get; } = [];
    public List<(Guid Unit, Guid Sector)> SectorsOfUnits { get; } = [];
    public List<MovedCoordinator> Coordinators { get; } = [];
    public RecordStore Records { get; }
    public ListParticipantProfiles List { get; }
    public ChangeParticipantProfile Change { get; }
    public ChangeParticipantsPlacement Place { get; }
    public IReadOnlyList<AuditRecord> Audit => audit;
    public List<string> Steps { get; } = [];
    public PeopleScope? ListedScope { get; private set; }
    public List<IReadOnlyCollection<Guid>> CoordinationAsked { get; } = [];
    public List<PlacementMove> Synced { get; } = [];

    public Guid Add(CompanyLevel level, Guid? unit = null, Guid? sector = null, string? registration = null, Guid? id = null)
    {
        var person = new Person(id ?? Guid.NewGuid(), level, unit, sector, registration);
        People.Add(person);
        return person.Id;
    }

    public bool IsInRole(string role) => false;

    public void Queue(AuditRecord record)
    {
        audit.Add(record);
        Steps.Add("audit");
    }

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return Task.CompletedTask;
    }

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IApplicationTransaction>(this);

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        Steps.Add("commit");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult(People.Where(person => person.Id == userId).Select(person => Standing(tenantId, person)).SingleOrDefault());

    public Task<IReadOnlyList<PersonStanding>> FindManyAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PersonStanding>>(
            People.Where(person => userIds.Contains(person.Id)).Select(person => Standing(tenantId, person)).ToArray());

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public Task<IReadOnlyList<ParticipantProfile>> ProfilesAsync(TenantId tenantId, PeopleScope scope, CancellationToken cancellationToken)
    {
        ListedScope = scope;
        return Task.FromResult<IReadOnlyList<ParticipantProfile>>(
            People.Where(person => scope.Includes(person.UnitId)).Select(person => person.Profile).ToArray());
    }

    public Task<IReadOnlyList<MovedCoordinator>> MovedCoordinatorsAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> moved,
        CancellationToken cancellationToken)
    {
        CoordinationAsked.Add(moved);
        Steps.Add("coordination");
        return Task.FromResult<IReadOnlyList<MovedCoordinator>>(Coordinators.Where(coordinator => moved.Contains(coordinator.Id)).ToArray());
    }

    public Task<PlacementTrainings> ChangedAsync(TenantId tenantId, IReadOnlyCollection<PlacementMove> moved, CancellationToken cancellationToken)
    {
        Synced.AddRange(moved);
        Steps.Add("sync");
        return Task.FromResult(new PlacementTrainings(moved.Count, 1, ["NR-35"]));
    }

    private static PersonStanding Standing(TenantId tenantId, Person person) =>
        new(tenantId, person.Id, "Pessoa", person.UnitId, person.Level, true, "pessoa", "PESSOA");

    /// <summary>Someone of the company, as the record and the access read them.</summary>
    internal sealed record Person(Guid Id, CompanyLevel Level, Guid? UnitId, Guid? SectorId, string? Registration)
    {
        public ParticipantProfile Profile => new(Id, Registration, null, null, UnitId, SectorId);
    }

    /// <summary>The records as the use cases read and change them: what was changed, placed and saved.</summary>
    internal sealed class RecordStore(ParticipantWorld world) : IParticipantRecordStore
    {
        public List<ParticipantProfile> Changed { get; } = [];
        public List<(IReadOnlyCollection<Guid> People, PlacementField Field, Guid? Value)> Placed { get; } = [];
        public List<IReadOnlyCollection<Guid>?> SectorAsks { get; } = [];

        public Task<ParticipantProfile?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(world.People.SingleOrDefault(person => person.Id == userId)?.Profile);

        /// <summary>What somebody else does to these people while this change waits for them.</summary>
        public Action? WhileWaiting { get; set; }

        public Task<IReadOnlyList<PlacedPerson>> HoldAsync(
            TenantId tenantId,
            PeopleScope scope,
            IReadOnlyCollection<Guid> userIds,
            CancellationToken cancellationToken)
        {
            WhileWaiting?.Invoke();
            world.Steps.Add("hold");
            return Task.FromResult<IReadOnlyList<PlacedPerson>>(world.People
                .Where(person => userIds.Contains(person.Id) && scope.Includes(person.UnitId))
                .Select(person => new PlacedPerson(person.Id, person.Level, person.UnitId, person.SectorId))
                .ToArray());
        }

        public Task<bool> RegistrationTakenAsync(TenantId tenantId, Guid userId, string registrationNumber, CancellationToken cancellationToken) =>
            Task.FromResult(world.People.Any(person => person.Id != userId && person.Registration == registrationNumber));

        public Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken) =>
            Task.FromResult(world.Units.Contains(unitId));

        public Task<bool> SectorOfferedAsync(
            TenantId tenantId,
            IReadOnlyCollection<Guid>? units,
            Guid sectorId,
            CancellationToken cancellationToken)
        {
            SectorAsks.Add(units);
            return Task.FromResult(world.Sectors.Contains(sectorId) &&
                (units is null || world.SectorsOfUnits.Any(link => link.Sector == sectorId && units.Contains(link.Unit))));
        }

        public Task ChangeAsync(TenantId tenantId, ParticipantProfile record, CancellationToken cancellationToken)
        {
            Changed.Add(record);
            world.Steps.Add("change");
            return Task.CompletedTask;
        }

        public Task PlaceAsync(
            TenantId tenantId, IReadOnlyCollection<Guid> userIds, PlacementField field, Guid? valueId, CancellationToken cancellationToken)
        {
            Placed.Add((userIds, field, valueId));
            world.Steps.Add("place");
            return Task.CompletedTask;
        }
    }
}
