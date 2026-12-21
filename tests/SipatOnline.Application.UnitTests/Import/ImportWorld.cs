using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Import;
using SipatOnline.Identity.Application.Participants;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Import;

/// <summary>
/// One company and whoever imports with the reach given: the people stored, its units and sectors, how many more fit, and
/// what the import read, wrote down, saved and asked of the trainings, in the order it did it. A password is accepted
/// from 6 characters on, as the platform's validators do, and kept as "hash:" and the password.
/// </summary>
internal sealed class ImportWorld : ITenantContext, ICurrentActor, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction,
    ICompanyPeopleStore, IParticipantImportStore, IPasswordRules, IParticipantArrival, IPlacementSync
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private readonly List<AuditRecord> audit = [];

    public ImportWorld(CompanyReach reach, bool inACompany = true)
    {
        CurrentTenantId = inACompany ? TenantId.New() : null;
        var clock = new FixedClock(Now);
        var access = new UserAccess(this, this, new FakeCompanyReach(reach));
        var journal = new UserJournal(this, this, this, this, clock);
        var planner = new ImportPlanner(new ImportLineJudge(new ImportLineUpdate(this), new ImportLineCreation(this)), this, clock);
        Import = new ImportParticipants(new CompanyPeopleAccess(access, this), this, planner, new ImportWriter(this, this, journal, this, this, clock));
    }

    public TenantId? CurrentTenantId { get; }
    public Guid Me { get; } = Guid.NewGuid();
    public string? UserId => Me.ToString();
    public ImportParticipants Import { get; }
    public Guid? ParticipantRole { get; set; } = Guid.NewGuid();
    public List<Stored> People { get; } = [];
    public List<CatalogEntry> Units { get; } = [];
    public List<CatalogEntry> Sectors { get; } = [];
    public RequiredProfileFields Rules { get; set; } = new(false, false, false, false, false);
    public CompanySeats? Seats { get; set; }
    public DomainError? SeatsFull { get; set; }
    public bool SaveFails { get; set; }
    public bool SyncFails { get; set; }
    public List<string> Steps { get; } = [];
    public ImportChanges? Saved { get; private set; }
    public List<UserId> Arrived { get; } = [];
    public List<PlacementMove> Synced { get; } = [];
    public IReadOnlyList<AuditRecord> Audit => audit;

    /// <summary>Whoever coordinates one unit of the company, listed: whoever comes without a unit goes into it.</summary>
    public static ImportWorld Coordinating(out Guid unit)
    {
        unit = Guid.NewGuid();
        var world = new ImportWorld(CompanyReach.Coordinator([unit]));
        world.Units.Add(new CatalogEntry(unit, ProfileText.CatalogKey("Obra Norte"), true));
        return world;
    }

    public static ImportRow Row(int row, string? name = null, string? login = null, string? registration = null, string? email = null,
        string? phone = null, string? unit = null, string? sector = null, string? password = null) =>
        new(row, name, login, registration, email, phone, unit, sector, password);

    public Guid Add(CompanyLevel level, string login, string name = "Pessoa Antiga", Guid? unit = null, Guid? sector = null,
        string? registration = null, string? email = null, string? password = null, bool nameLocked = false, Guid? id = null)
    {
        var person = new Stored(id ?? Guid.NewGuid(), login, level, name, unit, sector, registration, email,
            password is null ? null : "hash:" + password, nameLocked);
        People.Add(person);
        return person.Id;
    }

    public Guid AddUnit(string name, bool active = true) => AddTo(Units, name, active);

    public Guid AddSector(string name, bool active = true) => AddTo(Sectors, name, active);

    public Task<Result<ImportResult>> SaveAsync(params ImportRow[] rows) =>
        Import.HandleAsync(new ImportParticipantsCommand(false, rows), CancellationToken.None);

    public Task<Result<ImportResult>> PreviewAsync(params ImportRow[] rows) =>
        Import.HandleAsync(new ImportParticipantsCommand(true, rows), CancellationToken.None);

    public bool IsInRole(string role) => false;

    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        audit.Add(record);
        Steps.Add("audit");
        return Task.CompletedTask;
    }

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken)
    {
        Steps.Add("begin");
        return Task.FromResult<IApplicationTransaction>(this);
    }

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        Steps.Add("commit");
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        Steps.Add("dispose");
        return ValueTask.CompletedTask;
    }

    public Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) =>
        Task.FromResult<PersonStanding?>(null);

    public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PersonStanding>>([]);

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    public Task<bool> UnitListedAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken)
    {
        Steps.Add("unit-listed");
        return Task.FromResult(Units.Any(unit => unit.Id == unitId && unit.IsActive));
    }

    public Task<ImportRoster> LoadAsync(TenantId tenant, CompanyReach reach, bool forSaving, CancellationToken cancellationToken)
    {
        Steps.Add(forSaving ? "load:save" : "load:read");
        return Task.FromResult(new ImportRoster(ParticipantRole, People.Select(Read).ToArray(), Units.ToArray(), Sectors.ToArray(), Rules, Seats));
    }

    public Task<DomainError?> SeatsRefusalAsync(TenantId tenant, int adding, CompanyReach reach, CancellationToken cancellationToken)
    {
        Steps.Add($"seats:{adding}");
        return Task.FromResult(SeatsFull);
    }

    public Task<bool> SaveAsync(ImportChanges changes, CancellationToken cancellationToken)
    {
        Steps.Add("save");
        if (SaveFails) return Task.FromResult(false);
        Saved = changes;
        return Task.FromResult(true);
    }

    public Task LinkPlacedAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        Steps.Add("link");
        return Task.CompletedTask;
    }

    public Task<bool> AcceptsAsync(string password) => Task.FromResult(password.Length >= 6);

    public IReadOnlyList<string> Hash(IReadOnlyList<string> passwords) => passwords.Select(password => "hash:" + password).ToArray();

    public IReadOnlyList<bool> Differ(IReadOnlyList<PasswordCheck> checks) =>
        checks.Select(check => check.Hash != "hash:" + check.Password).ToArray();

    public Task<string> HashAsync(string password, CancellationToken cancellationToken) => Task.FromResult("hash:" + password);

    public Task<bool> MatchesAsync(string hash, string password, CancellationToken cancellationToken) => Task.FromResult(hash == "hash:" + password);

    public Task ArrivedAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("The sheet tells the trainings of everyone who arrived at once.");

    public Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken)
    {
        Arrived.AddRange(userIds);
        Steps.Add("arrived");
        return Task.CompletedTask;
    }

    public Task<PlacementTrainings> ChangedAsync(TenantId tenantId, IReadOnlyCollection<PlacementMove> moved, CancellationToken cancellationToken)
    {
        if (SyncFails) throw new InvalidOperationException("The trainings could not follow.");
        Synced.AddRange(moved);
        Steps.Add("sync");
        return Task.FromResult(new PlacementTrainings(moved.Count, 0, []));
    }

    private static Guid AddTo(List<CatalogEntry> catalog, string name, bool active)
    {
        var id = Guid.NewGuid();
        catalog.Add(new CatalogEntry(id, ProfileText.CatalogKey(name), active));
        return id;
    }

    /// <summary>Someone as the store reads them: a new copy each time, as from the database.</summary>
    private static ImportPerson Read(Stored stored) =>
        new(stored.Id, stored.Login, LoginIdentifier.Create(stored.Login).Value.NormalizedValue, stored.Level, stored.UnitId)
        {
            DisplayName = stored.Name,
            DisplayNameLocked = stored.NameLocked,
            PasswordHash = stored.PasswordHash,
            RegistrationNumber = stored.Registration,
            Email = stored.Email,
            SectorId = stored.SectorId,
        };

    /// <summary>Someone of the company as it is stored.</summary>
    internal sealed record Stored(Guid Id, string Login, CompanyLevel Level, string Name, Guid? UnitId, Guid? SectorId,
        string? Registration, string? Email, string? PasswordHash, bool NameLocked);

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
