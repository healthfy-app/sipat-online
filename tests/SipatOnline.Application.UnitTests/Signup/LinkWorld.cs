using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Links;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Links;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// One company's links and the door of its login page, for whoever administers it with the reach given. A key is sealed as
/// "sealed:" and the key; one sealed as "lost:" cannot be opened again. A change is only seen once it is committed.
/// </summary>
internal sealed class LinkWorld : ITenantContext, ICurrentActor, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction, ICompanyPeopleStore,
    ISignupLinkStore, ISignupDeskQueries, ISignupPlaceChecks, ISignupKeySeal
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private readonly List<AuditRecord> written = [];
    private readonly List<Action> staged = [];

    public LinkWorld(CompanyReach reach)
    {
        CurrentTenantId = TenantId.New();
        var clock = new FixedClock(Now);
        var people = new CompanyPeopleAccess(new UserAccess(this, this, new FakeCompanyReach(reach)), this);
        var keys = new SignupLinkKeys(this, clock);
        var views = new SignupLinkViews(keys, clock);
        var audited = new AuditedChange(this, this);
        var lines = new AuditLines(this, this, clock);
        var access = new SignupLinkAccess(people, this, Limits);
        var editor = new SignupLinkEditor(this, Limits, clock);
        var saver = new SignupLinkSaver(this, audited, lines, this, views);
        Desk = new GetSignupDesk(people, this, views, clock);
        Door = new ChangeSignupDoor(people, this, audited, lines, this, clock);
        Create = new CreateSignupLink(access, editor, keys, saver, clock);
        Change = new ChangeSignupLink(people, access, editor, saver);
        Rekey = new ChangeSignupLinkKey(access, this, keys, saver);
        Trust = new TrustSignupLink(access, saver);
        Remove = new RemoveSignupLink(access, this, audited, lines);
    }

    public SignupLimitOptions Limits { get; } = new();
    public TenantId? CurrentTenantId { get; }
    public TenantId Tenant => CurrentTenantId!.Value;
    public Guid Me { get; } = Guid.NewGuid();
    public string? UserId => Me.ToString();
    public GetSignupDesk Desk { get; }
    public ChangeSignupDoor Door { get; }
    public CreateSignupLink Create { get; }
    public ChangeSignupLink Change { get; }
    public ChangeSignupLinkKey Rekey { get; }
    public TrustSignupLink Trust { get; }
    public RemoveSignupLink Remove { get; }

    public Dictionary<Guid, SignupLinkRecord> Links { get; } = [];
    public SignupLinkRecord? StoredDoor { get; set; }
    public HashSet<Guid> ActiveUnits { get; } = [];
    public HashSet<(Guid Unit, Guid Sector)> UnitSectors { get; } = [];
    public HashSet<string> KeysElsewhere { get; } = [];
    public bool KeyRace { get; set; }
    public List<SignupLinkWaiting> Waiting { get; } = [];
    public List<(Guid? Unit, Guid? Link)> WaitingPeople { get; } = [];
    public SignupRosterCount Roster { get; set; } = new(0, 0);
    public int PeopleCount { get; set; }
    public int? MaxPeople { get; set; } = 300;
    public List<AuditRecord> Audit { get; } = [];

    public SignupLinkRecord AddLink(Guid? unit = null, SignupGate gate = SignupGate.Approval, bool instant = false, int misses = 0, string key = "ABCD1234")
    {
        var link = new SignupLinkRecord
        {
            Id = Guid.NewGuid(),
            TenantId = Tenant,
            Name = "Obra",
            UnitId = unit,
            Gate = gate,
            Instant = instant,
            Misses = misses,
            MaxPeople = 100,
            ExpiresAt = Now.AddDays(30),
            KeyHash = SignupKey.Hash(key),
            KeySealed = "sealed:" + key,
            Registration = SignupField.Required,
            CreatedAt = Now.AddDays(-Links.Count - 1)
        };
        Links[link.Id] = link;
        return link;
    }

    public static SignupLinkSettings Settings(string? name = "Obra Norte", Guid? unit = null, Guid? sector = null, bool rosterOnly = false, int places = 100,
        DateTimeOffset? expires = null, string? registration = "required", string? email = "none", bool instant = false, bool direct = false) =>
        new(name, unit, sector, rosterOnly, places, expires ?? Now.AddDays(30), true, registration, email, "none", "optional", instant, direct);

    public void Queue(AuditRecord record) => written.Add(record);

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
        return Task.CompletedTask;
    }

    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) => Task.FromResult<IApplicationTransaction>(this);

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        foreach (var change in staged) change();
        Audit.AddRange(written);
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        staged.Clear();
        written.Clear();
        return ValueTask.CompletedTask;
    }

    Task<PersonStanding?> ICompanyPeopleStore.FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public bool IsInRole(string role) => false;

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task<int> CountLinksAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(Links.Values.Count(link => link.TenantId == tenant && !link.AtLogin));

    public Task<SignupLinkRecord?> FindAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken) =>
        Task.FromResult(Links.TryGetValue(linkId, out var link) && link.TenantId == tenant && !link.AtLogin ? link : null);

    public Task<SignupLinkRecord> KeptDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken)
    {
        StoredDoor ??= Untouched(tenant, now) with { Id = Guid.NewGuid() };
        return Task.FromResult(StoredDoor);
    }

    public Task<bool> KeyTakenAsync(string keyHash, Guid exceptLinkId, CancellationToken cancellationToken) =>
        Task.FromResult(KeysElsewhere.Contains(keyHash) || Links.Values.Any(link => link.KeyHash == keyHash && link.Id != exceptLinkId));

    public Task<Result<Done>> AddAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        staged.Add(() => Links.Add(link.Id, link));
        return Task.FromResult(Done.Success);
    }

    public Task<Result<Done>> UpdateAsync(SignupLinkRecord link, CancellationToken cancellationToken)
    {
        if (KeyRace) return Task.FromResult<Result<Done>>(SignupLinkErrors.KeyTaken);
        staged.Add(() =>
        {
            if (link.AtLogin) StoredDoor = link;
            else Links[link.Id] = link;
        });
        return Task.FromResult(Done.Success);
    }

    public Task RemoveAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken)
    {
        staged.Add(() => Links.Remove(linkId));
        return Task.CompletedTask;
    }

    public Task<SignupCompanyFace> CompanyAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(new SignupCompanyFace("obra", "Obra Boa", "/logo.png", "#123456", MaxPeople));

    public Task<IReadOnlyList<SignupLinkRecord>> LinksAsync(TenantId tenant, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupLinkRecord>>(Links.Values.Where(link => !link.AtLogin).OrderByDescending(link => link.CreatedAt).ToArray());

    public Task<IReadOnlyList<SignupLinkWaiting>> WaitingByLinkAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupLinkWaiting>>(WaitingPeople.Where(person => scope.Includes(person.Unit))
            .GroupBy(person => person.Link).Select(group => new SignupLinkWaiting(group.Key, group.Count())).ToArray());

    public Task<SignupLinkRecord> DoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) => Task.FromResult(StoredDoor ?? Untouched(tenant, now));

    public Task<SignupRosterCount> RosterCountAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(Roster);

    public Task<int> PeopleAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(PeopleCount);

    public Task<int> WaitingAsync(Guid linkId, CancellationToken cancellationToken) => Task.FromResult(WaitingPeople.Count(person => person.Link == linkId));

    public Task<int?> MaxPeopleAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(MaxPeople);

    public Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(ActiveUnits.Contains(unitId));

    public Task<bool> SectorOfUnitAsync(TenantId tenant, Guid unitId, Guid sectorId, CancellationToken cancellationToken) => Task.FromResult(UnitSectors.Contains((unitId, sectorId)));

    public string Seal(string key) => "sealed:" + key;

    public string? Open(string sealedKey) => sealedKey.StartsWith("sealed:", StringComparison.Ordinal) ? sealedKey["sealed:".Length..] : null;

    private static SignupLinkRecord Untouched(TenantId tenant, DateTimeOffset now) => new()
    {
        TenantId = tenant,
        Name = SignupDoor.Name,
        AtLogin = true,
        MaxPeople = int.MaxValue,
        ExpiresAt = DateTimeOffset.MaxValue,
        Registration = SignupField.Required,
        Picture = SignupField.Optional,
        CreatedAt = now
    };
}
