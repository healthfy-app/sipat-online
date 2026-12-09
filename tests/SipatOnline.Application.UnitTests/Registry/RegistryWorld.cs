using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Registry;

namespace SipatOnline.Application.UnitTests.Registry;

/// <summary>One company's units and sectors, for someone with the reach given. A change is only seen once it is saved.</summary>
internal sealed class RegistryWorld : ITenantContext, ICurrentActor, IAuditTrail, IRegistryQueries, IRegistryStore, IUnitSectorStore, IProfileRulesStore
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private readonly Dictionary<(RegistryKind, Guid), RegistryEntry?> staged = [];
    private readonly List<(Guid, Guid, bool)> linking = [];
    private readonly List<AuditRecord> writing = [];
    private ProfileRules? stagedRules;

    public RegistryWorld(CompanyReach reach)
    {
        CurrentTenantId = TenantId.New();
        var clock = new SipatOnline.Application.UnitTests.Tenancy.Fakes.FixedClock(Now);
        var access = new RegistryAccess(new FakeCompanyReach(reach), this);
        var history = new RegistryHistory(this, this, this, clock);
        Get = new GetCompanyRegistry(access, this);
        Add = new AddRegistryItems(access, this, history, this, clock);
        Update = new UpdateRegistryItem(access, this, history, this);
        Drop = new RemoveRegistryItem(access, this, history);
        AddSectors = new AddUnitSectors(access, this, this, history, this, clock);
        RemoveSector = new RemoveUnitSector(access, this, this, history, this);
        Rules = new SaveProfileRules(access, this, this, history);
    }

    public TenantId? CurrentTenantId { get; }
    public Guid Tenant => CurrentTenantId!.Value.Value;
    public string? UserId => "me";
    public bool IsInRole(string role) => false;
    public GetCompanyRegistry Get { get; }
    public AddRegistryItems Add { get; }
    public UpdateRegistryItem Update { get; }
    public RemoveRegistryItem Drop { get; }
    public AddUnitSectors AddSectors { get; }
    public RemoveUnitSector RemoveSector { get; }
    public SaveProfileRules Rules { get; }

    public Dictionary<Guid, RegistryEntry> Units { get; } = [];
    public Dictionary<Guid, RegistryEntry> Sectors { get; } = [];
    public HashSet<(Guid Unit, Guid Sector)> Links { get; } = [];
    public HashSet<Guid> InUse { get; } = [];
    public Dictionary<(Guid Unit, Guid Sector), int> PeopleIn { get; } = [];
    public Dictionary<Guid, List<Guid>> Coordinators { get; } = [];
    public ProfileRules StoredRules { get; set; } = ProfileRules.None;
    public bool Race { get; set; }
    public List<AuditRecord> Audit { get; } = [];
    public int Saves { get; private set; }

    public RegistryEntry Unit(string name, bool active = true) => Put(Units, name, active);

    public RegistryEntry Sector(string name, bool active = true) => Put(Sectors, name, active);

    public Task<CompanyRegistry> LoadAsync(Guid tenant, CompanyReach reach, CancellationToken cancellationToken) =>
        Task.FromResult(new CompanyRegistry(
            Units.Values.Where(item => reach.Covers(item.Id)).OrderBy(item => item.Name).Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, 0)).ToArray(),
            Sectors.Values.OrderBy(item => item.Name).Select(item => new RegistryItem(item.Id, item.Name, item.IsActive, 0)).ToArray(),
            ProfileRules.None, Links.Select(link => new UnitSector(link.Unit, link.Sector, 0)).ToArray()));

    public Task<int> PeopleInAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) => Task.FromResult(InUse.Contains(id) ? 3 : 0);

    public Task<IReadOnlyList<RegistryEntry>> AllAsync(Guid tenant, RegistryKind kind, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<RegistryEntry>>(Of(kind).Values.ToArray());

    public Task<RegistryEntry?> FindAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) =>
        Task.FromResult(Of(kind).GetValueOrDefault(id));

    public Task<bool> NameTakenAsync(Guid tenant, RegistryKind kind, string nameKey, Guid exceptId, CancellationToken cancellationToken) =>
        Task.FromResult(Of(kind).Values.Any(item => item.NameKey == nameKey && item.Id != exceptId));

    public Task<bool> InUseAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken) => Task.FromResult(InUse.Contains(id));

    public void Put(Guid tenant, RegistryKind kind, RegistryEntry entry, DateTimeOffset now) => staged[(kind, entry.Id)] = entry;

    public void Remove(RegistryKind kind, Guid id) => staged[(kind, id)] = null;

    public Task<IReadOnlyList<Guid>> CoordinatorsOfAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<Guid>>(Coordinators.GetValueOrDefault(unitId) ?? []);

    public Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (Race)
        {
            staged.Clear();
            linking.Clear();
            writing.Clear();
            stagedRules = null;
            return Task.FromResult(false);
        }

        foreach (var ((kind, id), entry) in staged)
        {
            if (entry is null) Of(kind).Remove(id);
            else Of(kind)[id] = entry;
        }

        foreach (var (unit, sector, add) in linking)
        {
            if (add) Links.Add((unit, sector));
            else Links.Remove((unit, sector));
        }

        if (stagedRules is not null) StoredRules = stagedRules;
        Audit.AddRange(writing);
        staged.Clear();
        linking.Clear();
        writing.Clear();
        stagedRules = null;
        Saves++;
        return Task.FromResult(true);
    }

    public Task<bool> UnitExistsAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(Units.ContainsKey(unitId));

    public Task<ISet<Guid>> SectorsOfAsync(Guid unitId, CancellationToken cancellationToken) =>
        Task.FromResult<ISet<Guid>>(Links.Where(link => link.Unit == unitId).Select(link => link.Sector).ToHashSet());

    public void Link(Guid tenant, Guid unitId, Guid sectorId) => linking.Add((unitId, sectorId, true));

    public Task<bool> UnlinkAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken)
    {
        if (!Links.Contains((unitId, sectorId))) return Task.FromResult(false);
        linking.Add((unitId, sectorId, false));
        return Task.FromResult(true);
    }

    public Task<int> PeopleInAsync(Guid tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) =>
        Task.FromResult(PeopleIn.GetValueOrDefault((unitId, sectorId)));

    public Task<bool> PutAsync(Guid tenant, ProfileRules rules, CancellationToken cancellationToken)
    {
        if (rules == StoredRules) return Task.FromResult(false);
        stagedRules = rules;
        return Task.FromResult(true);
    }

    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        writing.Add(record);
        return Task.CompletedTask;
    }

    private Dictionary<Guid, RegistryEntry> Of(RegistryKind kind) => kind == RegistryKind.Unit ? Units : Sectors;

    private static RegistryEntry Put(Dictionary<Guid, RegistryEntry> into, string name, bool active)
    {
        var entry = new RegistryEntry(Guid.NewGuid(), name, SipatOnline.Identity.Domain.Users.ProfileText.CatalogKey(name), active);
        into[entry.Id] = entry;
        return entry;
    }
}
