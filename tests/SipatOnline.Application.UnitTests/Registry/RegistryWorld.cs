using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Registry;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Application.UnitTests.Registry;

/// <summary>One company's units and sectors, for someone with the reach given. A change is only seen once it is committed.</summary>
internal sealed class RegistryWorld : ITenantContext, ICurrentActor, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction,
    IAdministrationGuard, IRegistryQueries, IRegistryStore, IUnitSectorStore
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);

    private readonly List<Action> staged = [];
    private readonly List<AuditRecord> writing = [];

    public RegistryWorld(CompanyReach reach)
    {
        CurrentTenantId = TenantId.New();
        var access = new RegistryAccess(new FakeCompanyReach(reach), this);
        var audited = new AuditedChange(this, this);
        var lines = new AuditLines(this, this, new FixedClock(Now));
        Get = new GetCompanyRegistry(access, this);
        Find = new ListRegistryPeople(access, this);
        Add = new AddRegistryItems(access, this, this, audited, lines);
        Update = new UpdateRegistryItem(access, this, this, audited, lines);
        Drop = new RemoveRegistryItem(access, this, this, Coordination, audited, lines);
        AddSectors = new AddUnitSectors(access, this, this, this, audited, lines);
        RemoveSector = new RemoveUnitSector(access, this, this, audited, lines);
    }

    public TenantId? CurrentTenantId { get; }
    public string? UserId => "me";
    public bool IsInRole(string role) => false;

    public GetCompanyRegistry Get { get; }
    public ListRegistryPeople Find { get; }
    public AddRegistryItems Add { get; }
    public UpdateRegistryItem Update { get; }
    public RemoveRegistryItem Drop { get; }
    public AddUnitSectors AddSectors { get; }
    public RemoveUnitSector RemoveSector { get; }

    public Dictionary<Guid, RegistryEntry> Units { get; } = [];
    public Dictionary<Guid, RegistryEntry> Sectors { get; } = [];
    public HashSet<(Guid Unit, Guid Sector)> Links { get; } = [];
    public HashSet<Guid> InUse { get; } = [];
    public Dictionary<(Guid Unit, Guid Sector), int> PeopleIn { get; } = [];
    public List<(string Name, Guid? Unit)> Placed { get; } = [];
    public FakeCoordination Coordination { get; } = new();
    public bool Race { get; set; }
    public List<AuditRecord> Audit { get; } = [];
    public int Saves { get; private set; }

    public RegistryEntry Unit(string name, bool active = true) => Put(Units, name, active);
    public RegistryEntry Sector(string name, bool active = true) => Put(Sectors, name, active);

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) => Task.FromResult<IApplicationTransaction>(this);

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        foreach (var change in staged) change();
        Audit.AddRange(writing);
        Saves++;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        staged.Clear();
        writing.Clear();
        return ValueTask.CompletedTask;
    }

    public void Queue(AuditRecord record) => writing.Add(record);

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return Task.CompletedTask;
    }

    public Task<CompanyRegistry> LoadAsync(TenantId tenant, CompanyReach reach, CancellationToken cancellationToken) =>
        Task.FromResult(new CompanyRegistry(
            Units.Values.Where(item => reach.Covers(item.Id)).OrderBy(item => item.Name).Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, 0)).ToArray(),
            Sectors.Values.OrderBy(item => item.Name).Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, 0)).ToArray(),
            Links.Select(link => new UnitSector(link.Unit, link.Sector, 0)).ToArray()));

    public Task<Page<RegistryPerson>> PeopleAsync(TenantId tenant, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken)
    {
        var found = Placed.Where(person => scope.Includes(person.Unit)).Select(person => new RegistryPerson(Guid.NewGuid(), person.Name, person.Name, null, null)).ToArray();
        return Task.FromResult(list.Page.Of(found, found.Length));
    }

    public Task<int> PeopleInAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) => Task.FromResult(InUse.Contains(id) ? 3 : 0);

    public Task<IReadOnlyList<RegistryEntry>> AllAsync(TenantId tenant, RegistryKind kind, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RegistryEntry>>(Of(kind).Values.ToArray());

    public Task<RegistryEntry?> FindAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Of(kind).GetValueOrDefault(id));

    public Task<bool> NameTakenAsync(TenantId tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(Of(kind).Values.Any(item => item.NameKey == nameKey && item.Id != exceptId));

    public Task<bool> InUseAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) => Task.FromResult(InUse.Contains(id));

    public Task<bool> AddAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        foreach (var entry in entries) staged.Add(() => Of(kind).Add(entry.Id, entry));
        return Task.FromResult(!Race);
    }

    public Task<bool> UpdateAsync(TenantId tenant, RegistryKind kind, IReadOnlyCollection<RegistryEntry> entries, CancellationToken cancellationToken)
    {
        foreach (var entry in entries) staged.Add(() => Of(kind)[entry.Id] = entry);
        return Task.FromResult(!Race);
    }

    public Task RemoveAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken)
    {
        staged.Add(() => Of(kind).Remove(id));
        return Task.CompletedTask;
    }

    public Task<bool> UnitExistsAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(Units.ContainsKey(unitId));

    public Task<ISet<Guid>> SectorsOfAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) =>
        Task.FromResult<ISet<Guid>>(Links.Where(link => link.Unit == unitId).Select(link => link.Sector).ToHashSet());

    public Task LinkAsync(TenantId tenant, Guid unitId, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken)
    {
        foreach (var sector in sectorIds) staged.Add(() => Links.Add((unitId, sector)));
        return Task.CompletedTask;
    }

    public Task UnlinkAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken)
    {
        staged.Add(() => Links.Remove((unitId, sectorId)));
        return Task.CompletedTask;
    }

    public Task<int> PeopleInAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        Task.FromResult(PeopleIn.GetValueOrDefault((unitId, sectorId)));

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) =>
        Task.FromResult(true);

    private Dictionary<Guid, RegistryEntry> Of(RegistryKind kind) => kind == RegistryKind.Unit ? Units : Sectors;

    private static RegistryEntry Put(Dictionary<Guid, RegistryEntry> into, string name, bool active)
    {
        var entry = RegistryEntry.New(RegistryName.Create(name).Value) with { IsActive = active };
        into[entry.Id] = entry;
        return entry;
    }
}
