using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.People;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Desk;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// One company's desk of the signup: who waits (with their unit), the people it has, its HR list, and what the decisions
/// did, in order. A decision is only seen once it is committed; the history too.
/// </summary>
internal sealed class DeskWorld : ITenantContext, ICurrentActor, IAuditTrail, ICompanyPeopleStore, IApplicationUnitOfWork, IApplicationTransaction,
    ISignupQueueQueries, ISignupChecks, ISignupDecisionStore, ISignupCorrectionStore, ISignupSeats
{
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);

    private readonly List<AuditRecord> written = [];
    private readonly List<Action> staged = [];

    public DeskWorld(CompanyReach reach)
    {
        CurrentTenantId = TenantId.New();
        Reach = reach;
        var clock = new FixedClock(Now);
        var people = new CompanyPeopleAccess(new UserAccess(this, this, new FakeCompanyReach(reach)), this);
        var audited = new AuditedChange(this, this);
        var lines = new AuditLines(this, this, clock);
        var decisions = new SignupDecisions(people, audited, lines);
        var free = new SignupFreeLogins(Logins);
        var alerts = new SignupAlerts(this);
        Pulse = new GetSignupPulse(people, this);
        List = new ListSignupRequests(people, this, alerts);
        Clean = new ListCleanSignups(people, alerts);
        Picture = new GetSignupPicture(new FakeCompanyReach(reach), this, this);
        Approve = new ApproveSignups(decisions, new SignupApproval(this, this, this, free, Arrival, clock));
        Refuse = new RefuseSignups(decisions, this, clock);
        Unplace = new UnplaceSignups(decisions, this);
        Correct = new CorrectSignup(people, this, this, free, audited, lines);
    }

    public CompanyReach Reach { get; }
    public TenantId? CurrentTenantId { get; set; }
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
    public List<Person> People { get; } = [];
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
    public List<(Guid Link, int Count)> PlacesBack { get; } = [];
    public FakeArrival Arrival { get; } = new();
    public List<AuditRecord> Audit { get; } = [];

    public SignupDeskRequest Add(string name, string? registration = null, Guid? unit = null, Guid? link = null, string? login = null, bool generated = false,
        byte[]? picture = null, string? pictureVersion = null)
    {
        var normalized = (login ?? registration ?? name.Replace(' ', '.')).ToUpperInvariant();
        var request = new SignupDeskRequest
        {
            Id = Guid.NewGuid(),
            Name = name,
            NameKey = ProfileText.CatalogKey(name),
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

    public void Queue(AuditRecord record) => written.Add(record);

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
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
        foreach (var change in staged) change();
        Audit.AddRange(written);
        Committed = true;
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        staged.Clear();
        written.Clear();
        return ValueTask.CompletedTask;
    }

    // ISignupQueueQueries
    private IEnumerable<SignupDeskRequest> Pending(PeopleScope scope) =>
        Waiting.Where(item => !Decided.ContainsKey(item.Id) && scope.Includes(item.UnitId)).OrderBy(item => item.CreatedAt);

    public Task<SignupPulse> PulseAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        var all = Pending(scope).ToArray();
        return Task.FromResult(new SignupPulse(all.Length, all.Length == 0 ? null : all.Max(item => item.CreatedAt)));
    }

    private IEnumerable<SignupDeskRequest> Matching(SignupSearch search) =>
        Pending(search.Scope).Where(item => search.LinkId is null || item.LinkId == search.LinkId)
            .Where(item => search.Term is not { } term || item.NameKey.Contains(term, StringComparison.Ordinal) || item.Registration?.Contains(term, StringComparison.Ordinal) == true);

    public Task<(int Total, IReadOnlyList<SignupQueueRow> Rows)> PendingAsync(TenantId tenant, SignupSearch search, int offset, int take, CancellationToken cancellationToken)
    {
        var all = Matching(search)
            .Select(item => new SignupQueueRow(item.Id, item.Name, item.NameKey, item.Registration, item.Email, item.Phone, item.UnitId, item.SectorId, item.Login,
                item.NormalizedLogin, item.LoginGenerated, item.LinkId, "Link", item.CreatedAt, item.PictureVersion)).ToArray();
        return Task.FromResult<(int, IReadOnlyList<SignupQueueRow>)>((all.Length, all.Skip(offset).Take(take).ToArray()));
    }

    public Task<bool> HasRosterAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(Roster.Count > 0);

    public Task<Guid?> DoorIdAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(DoorId);

    public Task<SignupPlaceNames> PlaceNamesAsync(TenantId tenant, IReadOnlyCollection<Guid> unitIds, IReadOnlyCollection<Guid> sectorIds, CancellationToken cancellationToken) =>
        Task.FromResult(new SignupPlaceNames(ActiveUnits.Where(unitIds.Contains).ToDictionary(unit => unit, _ => "Obra Norte"),
            ActiveSectors.Where(sectorIds.Contains).ToDictionary(sector => sector, _ => "Solda")));

    public TenantId? PictureAskedOf { get; private set; }

    public Task<byte[]?> PictureAsync(Guid requestId, TenantId? tenant, PeopleScope scope, CancellationToken cancellationToken)
    {
        PictureAskedOf = tenant;
        return Task.FromResult(Pending(scope).SingleOrDefault(item => item.Id == requestId)?.Picture);
    }

    // ISignupChecks
    public Task<IReadOnlyList<string>> PeopleNamesAsync(TenantId tenant, PeopleScope scope, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(People.Where(person => scope.Includes(person.Unit)).Select(person => person.Name).ToArray());

    public Task<IReadOnlyList<SignupListed>> ListedAsync(TenantId tenant, SignupSearch search, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupListed>>([.. from item in Matching(search)
            join line in Roster on item.Registration equals line.Key
            where line.Value.UserId is null
                && People.All(person => person.Registration != item.Registration && (item.LoginGenerated || person.NormalizedLogin != item.NormalizedLogin))
            select new SignupListed(item.Id, item.Name, item.NameKey, line.Value.Name)]);

    public Task<SignupTaken> TakenAsync(TenantId tenant, IReadOnlyCollection<string> logins, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken) =>
        Task.FromResult(new SignupTaken(People.Select(person => person.NormalizedLogin).Where(logins.Contains).ToHashSet(StringComparer.Ordinal),
            People.Select(person => person.Registration).OfType<string>().Where(registrations.Contains).ToHashSet(StringComparer.Ordinal)));

    public Task<IReadOnlyDictionary<string, SignupRosterMatch>> RosterLinesAsync(TenantId tenant, IReadOnlyCollection<string> registrations, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyDictionary<string, SignupRosterMatch>>(Roster.Where(line => registrations.Contains(line.Key)).ToDictionary(line => line.Key, line => line.Value));

    // ISignupDecisionStore
    public Task<IReadOnlyList<SignupDeskRequest>> HoldAsync(TenantId tenant, PeopleScope scope, IReadOnlyCollection<Guid> ids, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupDeskRequest>>(Pending(scope).Where(item => ids.Contains(item.Id)).ToArray());

    public Task<bool> AdmitAsync(TenantId tenant, IReadOnlyList<SignupAdmission> admitted, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var (requestId, account) in admitted)
        {
            staged.Add(() => Accounts.Add(account));
            staged.Add(() => Decided[requestId] = (SignupStatus.Approved, account.Person.Account.Id.Value, decidedBy));
        }

        return Task.FromResult(!SaveConflicts);
    }

    public Task RefuseAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, Guid? decidedBy, DateTimeOffset now, CancellationToken cancellationToken)
    {
        foreach (var id in requestIds) staged.Add(() => Decided[id] = (SignupStatus.Refused, null, decidedBy));
        return Task.CompletedTask;
    }

    public Task ReturnPlacesAsync(Guid linkId, int count, CancellationToken cancellationToken)
    {
        staged.Add(() => PlacesBack.Add((linkId, count)));
        return Task.CompletedTask;
    }

    public Task UnplaceAsync(TenantId tenant, IReadOnlyCollection<Guid> requestIds, CancellationToken cancellationToken)
    {
        foreach (var id in requestIds) staged.Add(() => Put(Find(id) with { UnitId = null, SectorId = null }));
        return Task.CompletedTask;
    }

    // ISignupCorrectionStore
    public Task<bool> UnitIsActiveAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken) => Task.FromResult(ActiveUnits.Contains(unitId));

    public Task<bool> SectorAllowedAsync(TenantId tenant, Guid? unitId, Guid sectorId, bool wholeCompany, CancellationToken cancellationToken) =>
        Task.FromResult(ActiveSectors.Contains(sectorId) && (wholeCompany || UnitSectors.Contains((unitId, sectorId))));

    public Task<bool> RegistrationTakenAsync(TenantId tenant, Guid exceptRequestId, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        Task.FromResult(People.Any(person => person.NormalizedLogin == normalizedLogin || person.Registration == registration) ||
            Pending(PeopleScope.Everyone).Any(item => item.Id != exceptRequestId && item.NormalizedLogin == normalizedLogin));

    public Task<bool> SaveAsync(TenantId tenant, SignupDeskRequest request, CancellationToken cancellationToken)
    {
        staged.Add(() => Put(request));
        return Task.FromResult(!SaveConflicts);
    }

    private void Put(SignupDeskRequest request) => Waiting[Waiting.FindIndex(item => item.Id == request.Id)] = request;

    // ISignupSeats
    public Task<DomainError?> RefusalAsync(TenantId tenant, int adding, bool told, CancellationToken cancellationToken)
    {
        SeatsToldTheNumbers = told;
        return Task.FromResult(SeatsFull);
    }

    /// <summary>The logins of the company and of who waits, for a login made from a name.</summary>
    internal sealed class LoginBook : ISignupEntryStore
    {
        public HashSet<string> Taken { get; } = new(StringComparer.Ordinal);

        public Task<ISet<string>> LoginsTakenAsync(TenantId tenant, string prefix, CancellationToken cancellationToken) =>
            Task.FromResult<ISet<string>>(Taken.Where(login => login.StartsWith(prefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal));

        public Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SignupDoorLine> DoorLineAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> HasSeatAsync(TenantId tenant, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<Result<Done>> SaveAsync(SignupRequestRecord request, NewSignupAccount? account, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>Someone the company already has.</summary>
    internal sealed record Person(string Name, string NormalizedLogin, string? Registration, Guid? Unit);
}
