using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// One company's desk of the signup: who waits (with their unit), the people it has, its HR list, and what the decisions
/// did, in order. A decision is only seen once it is committed; the history too.
/// </summary>
internal sealed class DeskWorld : ITenantContext, ICurrentActor, IAuditTrail, ICompanyPeopleStore, IApplicationUnitOfWork, IApplicationTransaction,
    ISignupQueueQueries, ISignupDecisionStore, ISignupCorrectionStore, ISignupSeats, ISignupAdmissions
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private readonly List<AuditRecord> written = [];
    private readonly List<Action> staged = [];
    private bool saved;

    public DeskWorld(CompanyReach reach, bool operation = false)
    {
        CurrentTenantId = TenantId.New();
        Reach = reach;
        var clock = new FixedClock(Now);
        var people = new CompanyPeopleAccess(new UserAccess(this, this, new FakeCompanyReach(reach)), this);
        var history = new SignupDeskHistory(this, this, this, clock);
        var free = new SignupFreeLogins(Logins);
        var alerts = new SignupAlerts(this);
        Pulse = new GetSignupPulse(people, this);
        List = new ListSignupRequests(people, this, alerts);
        Clean = new ListCleanSignups(people, this, alerts);
        Picture = new GetSignupPicture(new FakeCompanyReach(reach), this, this);
        Approve = new ApproveSignups(people, this, this, this, new SignupApproval(this, free, history, clock), this);
        Refuse = new RefuseSignups(people, this, this, history, clock);
        Unplace = new UnplaceSignups(people, this, this, history);
        Correct = new CorrectSignup(people, this, free, history);
    }

    public CompanyReach Reach { get; }
    public TenantId? CurrentTenantId { get; set; }
    public Guid Tenant => CurrentTenantId!.Value.Value;
    public Guid Me { get; } = Guid.NewGuid();
    public string? UserId => Me.ToString();
    public GetSignupPulse Pulse { get; }
    public ListSignupRequests List { get; }
    public ListCleanSignups Clean { get; }
    public GetSignupPicture Picture { get; }
    public ApproveSignups Approve { get; }
    public RefuseSignups Refuse { get; }
    public UnplaceSignups Unplace { get; }
    public CorrectSignup Correct { get; }
    public LoginBook Logins { get; } = new();

    public List<SignupDeskRequest> Waiting { get; } = [];
    public Dictionary<Guid, (SignupStatus Status, Guid? UserId, Guid? DecidedBy)> Decided { get; } = [];
    public List<SignupKnownPerson> People { get; } = [];
    public Dictionary<string, SignupRosterMatch> Roster { get; } = new(StringComparer.Ordinal);
    public HashSet<Guid> ActiveUnits { get; } = [];
    public HashSet<Guid> ActiveSectors { get; } = [];
    public HashSet<(Guid? Unit, Guid Sector)> UnitSectors { get; } = [];
    public Guid? DoorId { get; set; }
    public DomainError? SeatsFull { get; set; }
    public bool? SeatsToldTheNumbers { get; private set; }
    public bool SaveConflicts { get; set; }
    public bool Committed { get; private set; }
    public List<NewSignupAccount> Accounts { get; } = [];
    public List<string?> PictureVersions { get; } = [];
    public List<(Guid Link, int Count)> PlacesBack { get; } = [];
    public List<Guid> Admitted { get; } = [];
    public List<AuditRecord> Audit { get; } = [];

    public SignupDeskRequest Add(string name, string? registration = null, Guid? unit = null, Guid? link = null, string? login = null, bool generated = false,
        byte[]? picture = null, string? pictureVersion = null)
    {
        var normalized = (login ?? registration ?? name.Replace(' ', '.')).ToUpperInvariant();
        var request = new SignupDeskRequest
        {
            Id = Guid.NewGuid(),
            Name = name,
            NameKey = SipatOnline.Identity.Domain.Users.ProfileText.CatalogKey(name),
            Registration = registration,
            UnitId = unit,
            LinkId = link,
            Login = login ?? registration ?? normalized,
            NormalizedLogin = normalized,
            LoginGenerated = generated,
            PasswordHash = "hash:" + name,
            Picture = picture,
            PictureVersion = pictureVersion,
            CreatedAt = Now.AddMinutes(Waiting.Count)
        };
        Waiting.Add(request);
        return request;
    }

    public SignupDeskRequest Find(Guid id) => Waiting.Single(item => item.Id == id);

    // ICurrentActor, IAuditTrail, ICompanyPeopleStore
    public bool IsInRole(string role) => false;

    public Task WriteAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        written.Add(record);
        return Task.CompletedTask;
    }

    public Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<IReadOnlyList<PersonStanding>> FindManyAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, CancellationToken cancellationToken) =>
        throw new NotSupportedException();

    public Task LockCompanyAsync(TenantId tenantId, CancellationToken cancellationToken) => throw new NotSupportedException();

    public Task<bool> OthersAdministerAsync(TenantId tenantId, IReadOnlyCollection<Guid> leaving, CancellationToken cancellationToken) => throw new NotSupportedException();

    // IApplicationUnitOfWork, IApplicationTransaction
    public Task<IApplicationTransaction> BeginTransactionAsync(CancellationToken cancellationToken) => Task.FromResult<IApplicationTransaction>(this);

    public Task CommitAsync(CancellationToken cancellationToken)
    {
        if (!saved) Apply();
        Committed = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        staged.Clear();
        written.Clear();
        return ValueTask.CompletedTask;
    }

    private void Apply()
    {
        foreach (var change in staged) change();
        staged.Clear();
        Audit.AddRange(written);
        written.Clear();
    }

    // ISignupQueueQueries
    private IEnumerable<SignupDeskRequest> Pending(PeopleScope scope) =>
        Waiting.Where(item => !Decided.ContainsKey(item.Id) && scope.Includes(item.UnitId)).OrderBy(item => item.CreatedAt);

    public Task<SignupPulse> PulseAsync(Guid tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        var all = Pending(scope).ToArray();
        return Task.FromResult(new SignupPulse(all.Length, all.Length == 0 ? null : all.Max(item => item.CreatedAt)));
    }

    public Task<IReadOnlyList<SignupQueueRow>> PendingAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupQueueRow>>(Pending(scope).Where(item => linkId is null || item.LinkId == linkId)
            .Where(item => term is null || item.NameKey.Contains(term, StringComparison.Ordinal) || item.Registration?.Contains(term, StringComparison.Ordinal) == true)
            .Select(item => new SignupQueueRow(item.Id, item.Name, item.NameKey, item.Registration, item.Email, item.Phone, item.UnitId, item.SectorId, item.Login,
                item.NormalizedLogin, item.LoginGenerated, item.LinkId, "Link", item.CreatedAt, item.PictureVersion)).ToArray());

    public async Task<int> PendingCountAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, CancellationToken cancellationToken) =>
        (await PendingAsync(tenant, scope, linkId, term, cancellationToken)).Count;

    public async Task<IReadOnlyList<SignupQueueRow>> PendingPageAsync(Guid tenant, PeopleScope scope, Guid? linkId, string? term, int offset, int take,
        CancellationToken cancellationToken) =>
        (await PendingAsync(tenant, scope, linkId, term, cancellationToken)).Skip(offset).Take(take).ToArray();

    public Task<bool> HasRosterAsync(Guid tenant, CancellationToken cancellationToken) => Task.FromResult(Roster.Count > 0);

    public Task<Guid?> DoorIdAsync(Guid tenant, CancellationToken cancellationToken) => Task.FromResult(DoorId);

    public Task<SignupPlaceNames> PlaceNamesAsync(Guid tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken) =>
        Task.FromResult(new SignupPlaceNames(ActiveUnits.Where(unitIds.Contains).ToDictionary(unit => unit, _ => "Obra Norte"),
            ActiveSectors.Where(sectorIds.Contains).ToDictionary(sector => sector, _ => "Solda")));

    public Guid? PictureAskedOf { get; private set; }

    public Task<byte[]?> PictureAsync(Guid requestId, Guid? tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        PictureAskedOf = tenant;
        return Task.FromResult(Pending(scope).SingleOrDefault(item => item.Id == requestId)?.Picture);
    }

    public Task<IReadOnlyList<SignupKnownPerson>> KnownPeopleAsync(Guid tenant, CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<SignupKnownPerson>>(People);

    public Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(Guid tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, SignupRosterMatch>>(Roster.Where(line => registrations.Contains(line.Key)).ToDictionary(line => line.Key, line => line.Value));

    // ISignupDecisionStore
    public Task LockAsync(Guid tenant, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) => Task.CompletedTask;

    public Task<IReadOnlyList<SignupDeskRequest>> PendingAsync(Guid tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupDeskRequest>>(Pending(scope).Where(item => ids.Contains(item.Id)).ToArray());

    public Task<SignupTaken> TakenAsync(Guid tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken) =>
        Task.FromResult(new SignupTaken(People.Select(person => person.NormalizedLogin).Where(logins.Contains).ToHashSet(StringComparer.Ordinal),
            People.Select(person => person.Registration).OfType<string>().Where(registrations.Contains).ToHashSet(StringComparer.Ordinal)));

    public Task<Guid> AdmitAsync(NewSignupAccount account, string? pictureVersion, CancellationToken cancellationToken)
    {
        var id = Guid.NewGuid();
        staged.Add(() =>
        {
            Accounts.Add(account);
            PictureVersions.Add(pictureVersion);
        });
        return Task.FromResult(id);
    }

    public void Decide(Guid requestId, SignupStatus status, Guid? userId, Guid? decidedBy, DateTimeOffset now) =>
        staged.Add(() => Decided[requestId] = (status, userId, decidedBy));

    void ISignupDecisionStore.Unplace(Guid requestId) =>
        staged.Add(() => Waiting[Waiting.FindIndex(item => item.Id == requestId)] = Find(requestId) with { UnitId = null, SectorId = null });

    public Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken)
    {
        staged.Add(() => PlacesBack.Add((linkId, count)));
        return Task.CompletedTask;
    }

    public Task<bool> SaveAsync(CancellationToken cancellationToken)
    {
        if (SaveConflicts)
        {
            staged.Clear();
            written.Clear();
            return Task.FromResult(false);
        }

        Apply();
        saved = true;
        return Task.FromResult(true);
    }

    // ISignupCorrectionStore
    public Task<SignupDeskRequest?> FindPendingAsync(Guid tenant, PeopleScope scope, Guid requestId, CancellationToken cancellationToken) =>
        Task.FromResult(Pending(scope).SingleOrDefault(item => item.Id == requestId));

    public Task<bool> UnitIsActiveAsync(Guid tenant, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(ActiveUnits.Contains(unitId));

    public Task<bool> SectorAllowedAsync(Guid tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken) =>
        Task.FromResult(ActiveSectors.Contains(sectorId) && (wholeCompany || UnitSectors.Contains((unitId, sectorId))));

    public Task<bool> RegistrationTakenAsync(Guid tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        Task.FromResult(People.Any(person => person.NormalizedLogin == normalizedLogin || person.Registration == registration) ||
            Pending(PeopleScope.Everyone).Any(item => item.Id != exceptRequestId && item.NormalizedLogin == normalizedLogin));

    public Task<bool> SaveAsync(SignupDeskRequest request, CancellationToken cancellationToken)
    {
        if (SaveConflicts)
        {
            written.Clear();
            return Task.FromResult(false);
        }

        Waiting[Waiting.FindIndex(item => item.Id == request.Id)] = request;
        Audit.AddRange(written);
        written.Clear();
        return Task.FromResult(true);
    }

    // ISignupSeats, ISignupAdmissions
    public Task<DomainError?> RefusalAsync(Guid tenant, int adding, bool told, CancellationToken cancellationToken)
    {
        SeatsToldTheNumbers = told;
        return Task.FromResult(SeatsFull);
    }

    public Task AdmittedAsync(Guid tenant, IReadOnlyList<Guid> userIds, CancellationToken cancellationToken)
    {
        Admitted.AddRange(userIds);
        return Task.CompletedTask;
    }

    /// <summary>The logins of the company and of who waits, for a login made from a name.</summary>
    internal sealed class LoginBook : ISignupEntryStore
    {
        public HashSet<string> Taken { get; } = new(StringComparer.Ordinal);

        public Task<ISet<string>> LoginsTakenAsync(Guid tenant, string prefix, CancellationToken cancellationToken) =>
            Task.FromResult<ISet<string>>(Taken.Where(login => login.StartsWith(prefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal));

        public Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<SignupDoorLine> DoorLineAsync(Guid tenant, Guid linkId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> HasSeatAsync(Guid tenant, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Guid> AddAccountAsync(NewSignupAccount account, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<SignupSaveOutcome> SaveAsync(SignupRequestRecord request, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    private sealed class FixedClock(DateTimeOffset now) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => now;
    }
}
