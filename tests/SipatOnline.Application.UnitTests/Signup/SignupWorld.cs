using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Passwords;
using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Identity.Application.Signup;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Signup;
using SipatOnline.Identity.Domain.Signup.Roster;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Application.UnitTests.Signup;

/// <summary>
/// One company at its own address: a link, its login page, its HR list, who has an account and who waits, and what the
/// signup counted, saved and asked of the trainings, in the order it did it. A password is kept as "hash:" and the
/// password; what is saved stays only when the transaction commits.
/// </summary>
internal sealed class SignupWorld : ITenantContext, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction, ISignupLinks, ISignupDirectory,
    ISignupRequestQueries, ISignupEntryStore, IParticipantArrival, IPasswordRules, ILoginAttemptCounter
{
    public const string Key = "ABCDE-FGHJK-MNPQR";
    public const string Receipt = "recibo-do-aparelho-com-quarenta-caracteres-ou-mais";
    public const string Address = "203.0.113.7";
    public const string Password = "Senha123";
    public static readonly DateTimeOffset Now = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private NewSignupAccount? stagedAccount;
    private readonly List<AuditRecord> stagedAudit = [];
    private SignupRequestRecord? stagedRequest;

    public SignupWorld()
    {
        Link = new SignupLinkState(Guid.NewGuid(), Tenant, "Obra Norte", SignupKey.Hash(SignupKey.Normalize(Key)!), false, true, Now.AddDays(7), 0, 100,
            SignupGate.Approval, false, false, null, null, SignupField.Required, SignupField.None, SignupField.None, SignupField.None);
        Door = new SignupLinkState(Guid.Empty, Tenant, SignupDoor.Name, "", true, true, DateTimeOffset.MaxValue, 0, int.MaxValue,
            SignupGate.Approval, false, false, null, null, SignupField.Required, SignupField.None, SignupField.None, SignupField.Optional);
        var clock = new FixedClock(Now);
        var finder = new SignupLinkFinder(this, this, clock);
        var refusals = new SignupRefusalCounter(this, Limits, clock);
        var people = new SignupPersonCheck(this);
        var receipts = new SignupReceipts(this);
        var screening = new SignupScreening(new SignupFormReader(this), this, people, this, refusals);
        var enrollment = new SignupEnrollment(this, finder, new SignupEntryWriter(new AuditedChange(this, this), this, finder, new SignupFreeLogins(this), this, clock), people, receipts);
        Register = new RegisterSignup(this, receipts, finder, refusals, screening, enrollment);
        Open = new OpenSignup(finder, this);
        Availability = new GetSignupAvailability(this, this, clock);
        Status = new GetSignupStatus(this, receipts);
        Pending = new PendingSignups(this, this, this);
    }

    public SignupLimitOptions Limits { get; } = new();
    public TenantId Tenant { get; } = TenantId.New();
    public bool InACompany { get; set; } = true;
    public TenantId? CurrentTenantId => InACompany ? Tenant : null;
    public RegisterSignup Register { get; }
    public OpenSignup Open { get; }
    public GetSignupAvailability Availability { get; }
    public GetSignupStatus Status { get; }
    public PendingSignups Pending { get; }

    public SignupLinkState Link { get; set; }
    public SignupLinkState Door { get; set; }
    /// <summary>What happens to the link between finding it and taking a place in it; with it, no place is taken.</summary>
    public Func<SignupLinkState, SignupLinkState>? Meanwhile { get; set; }
    public SignupAvailability Offered { get; set; } = new(false, true);
    public List<SignupUnit> Units { get; } = [];
    public Dictionary<Guid, SignupPlace> Sectors { get; } = [];
    public Dictionary<string, ListedPerson> Roster { get; } = [];
    public List<(string NormalizedLogin, string Registration, string Name)> People { get; } = [];
    public List<(string NormalizedLogin, string? Registration, string PasswordHash)> Waiting { get; } = [];
    public HashSet<string> Taken { get; } = new(StringComparer.Ordinal);
    public int? MaxPeople { get; set; } = 50;
    public int DoorWaiting { get; set; }
    public int LinkMisses { get; set; }
    public int CountedMisses { get; private set; }
    public bool HasSeat { get; set; } = true;
    public bool ClaimWorks { get; set; } = true;
    /// <summary>Why each of the next saves is refused; without any left, they are saved.</summary>
    public Queue<DomainError> SaveRefusals { get; } = new();
    /// <summary>The request the same device got in with at the same moment, when a save finds its receipt taken.</summary>
    public SignupRequestFacts? Twin { get; set; }
    public Dictionary<(string Key, DateTimeOffset Window), int> Attempts { get; } = [];
    public Dictionary<string, SignupRequestFacts> Requests { get; } = new(StringComparer.Ordinal);
    public Dictionary<Guid, SignupAccountFacts> Accounts { get; } = [];
    public Dictionary<Guid, string> PlaceNames { get; } = [];
    public List<SignupRequestRecord> Saved { get; } = [];
    public List<NewSignupAccount> Created { get; } = [];
    public List<(Guid Line, Guid Account)> Claimed { get; } = [];
    public List<AuditRecord> Audit { get; } = [];
    public List<Guid> Arrived { get; } = [];
    public List<string> Steps { get; } = [];

    public static string ReceiptHash => SignupKey.ReceiptHash(Receipt)!;

    public static string Normalized(string login) => LoginIdentifier.Create(login).Value.NormalizedValue;

    public static RegisterSignupCommand Form(string name = "Maria Souza", string? registration = "4521", string? password = Password, bool door = false,
        Guid? unitId = null, Guid? sectorId = null, string? key = Key, string? receipt = Receipt) =>
        new(door ? null : key, receipt, name, registration, null, null, unitId, sectorId, password, null, door, Address);

    /// <summary>Puts someone on the HR list, with the registration of the form.</summary>
    public ListedPerson PutOnTheList(string name, Guid? unit = null, Guid? sector = null) =>
        Roster["4521"] = new ListedPerson(Guid.NewGuid(), "4521", name, unit, sector, null);

    public Task<Result<SignupReceipt>> RegisterAsync(RegisterSignupCommand form) => Register.HandleAsync(form, CancellationToken.None);

    public int Counted((string Key, DateTimeOffset Minute) window) => Attempts.GetValueOrDefault(window);

    // ITenantContext, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction
    public void Queue(AuditRecord record)
    {
        Steps.Add("audit");
        stagedAudit.Add(record);
    }

    public Task KeepAsync(AuditRecord record, CancellationToken cancellationToken)
    {
        Queue(record);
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
        if (stagedRequest is { } request)
        {
            Saved.Add(request);
            Requests[request.ReceiptHash] = new SignupRequestFacts(request.Status, request.UserId, request.Waiting?.Login ?? "", request.Waiting?.Name ?? "",
                request.Waiting?.UnitId, request.Waiting?.SectorId);
        }

        if (stagedAccount is { Person: var person })
        {
            Created.Add(stagedAccount);
            Accounts[person.Account.Id.Value] = new SignupAccountFacts(person.Account.LoginIdentifier.Value, person.Account.DisplayName.Value, person.UnitId, person.SectorId);
        }

        Audit.AddRange(stagedAudit);
        Discard();
        return Task.CompletedTask;
    }

    public ValueTask DisposeAsync()
    {
        Steps.Add("dispose");
        Discard();
        return ValueTask.CompletedTask;
    }

    private void Discard()
    {
        stagedRequest = null;
        stagedAccount = null;
        stagedAudit.Clear();
    }

    // ISignupLinks
    public Task<SignupAvailability> AvailabilityAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) => Task.FromResult(Offered);

    public Task<SignupLinkState?> ByKeyAsync(TenantId tenant, string keyHash, CancellationToken cancellationToken) =>
        Task.FromResult(Link.TenantId == tenant && Link.KeyHash == keyHash && !Link.AtLogin ? Link : null);

    public Task<SignupLinkState?> ByIdAsync(Guid linkId, string keyHash, CancellationToken cancellationToken) =>
        Task.FromResult(Link.Id == linkId && Link.KeyHash == keyHash ? Link : Door.Id == linkId ? Door : null);

    public Task<SignupLinkState> DoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken) => Task.FromResult(Door);

    public Task KeepDoorAsync(TenantId tenant, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Steps.Add("keep-door");
        if (Door.Id == Guid.Empty) Door = Door with { Id = Guid.NewGuid() };
        return Task.CompletedTask;
    }

    public Task CountMissAsync(Guid linkId, CancellationToken cancellationToken)
    {
        CountedMisses++;
        return Task.CompletedTask;
    }

    // ISignupDirectory
    public Task<string> CompanyNameAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult("Damare");

    public Task<IReadOnlyList<SignupUnit>> UnitsAsync(TenantId tenant, Guid? onlyUnit, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<SignupUnit>>(Units.Where(unit => onlyUnit is null || unit.Id == onlyUnit).ToArray());

    public Task<SignupPlace?> SectorAsync(TenantId tenant, Guid sectorId, CancellationToken cancellationToken) => Task.FromResult(Sectors.GetValueOrDefault(sectorId));

    public Task<ListedPerson?> RosterLineAsync(TenantId tenant, string registration, CancellationToken cancellationToken) =>
        Task.FromResult(Roster.GetValueOrDefault(registration));

    public Task<bool> HasRosterAsync(TenantId tenant, CancellationToken cancellationToken) => Task.FromResult(Roster.Count > 0);

    public Task<IReadOnlyList<string>> OwnerNamesAsync(TenantId tenant, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<string>>(People.Where(person => person.NormalizedLogin == normalizedLogin || person.Registration == registration)
            .Select(person => person.Name).ToArray());

    public Task<bool> IsWaitingAsync(TenantId tenant, string normalizedLogin, string registration, CancellationToken cancellationToken) =>
        Task.FromResult(Waiting.Any(person => person.NormalizedLogin == normalizedLogin || person.Registration == registration));

    public Task<string?> WaitingPasswordHashAsync(TenantId tenant, string normalizedLogin, CancellationToken cancellationToken) =>
        Task.FromResult(Waiting.Where(person => person.NormalizedLogin == normalizedLogin).Select(person => person.PasswordHash).FirstOrDefault());

    // ISignupRequestQueries
    public Task<SignupRequestFacts?> RequestAsync(TenantId tenant, string receiptHash, CancellationToken cancellationToken) =>
        Task.FromResult(Requests.GetValueOrDefault(receiptHash));

    public Task<SignupAccountFacts?> ActiveAccountAsync(Guid? userId, CancellationToken cancellationToken) =>
        Task.FromResult(userId is { } id ? Accounts.GetValueOrDefault(id) : null);

    public Task<(string? Unit, string? Sector)> PlaceNamesAsync(Guid? unitId, Guid? sectorId, CancellationToken cancellationToken) =>
        Task.FromResult((unitId is { } unit ? PlaceNames.GetValueOrDefault(unit) : null, sectorId is { } sector ? PlaceNames.GetValueOrDefault(sector) : null));

    // ISignupEntryStore
    public Task<bool> TakePlaceAsync(Guid linkId, string keyHash, bool missed, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Steps.Add(missed ? "take:missed" : "take");
        if (Meanwhile is null) return Task.FromResult(true);
        Link = Meanwhile(Link);
        return Task.FromResult(false);
    }

    public Task<SignupDoorLine> DoorLineAsync(TenantId tenant, Guid linkId, CancellationToken cancellationToken)
    {
        Steps.Add("door-line");
        return Task.FromResult(new SignupDoorLine(DoorWaiting, MaxPeople));
    }

    public Task<ISet<string>> LoginsTakenAsync(TenantId tenant, string prefix, CancellationToken cancellationToken)
    {
        Steps.Add("logins");
        return Task.FromResult<ISet<string>>(Taken.Where(login => login.StartsWith(prefix, StringComparison.Ordinal)).ToHashSet(StringComparer.Ordinal));
    }

    public Task<SignupLinkMisses> MissesAsync(Guid linkId, CancellationToken cancellationToken)
    {
        Steps.Add("misses");
        return Task.FromResult(new SignupLinkMisses(LinkMisses, Link.MaxPeople));
    }

    public Task<bool> HasSeatAsync(TenantId tenant, CancellationToken cancellationToken)
    {
        Steps.Add("seat");
        return Task.FromResult(HasSeat);
    }

    public Task<bool> ClaimAsync(Guid rosterLineId, Guid accountId, DateTimeOffset now, CancellationToken cancellationToken)
    {
        Steps.Add("claim");
        if (ClaimWorks) Claimed.Add((rosterLineId, accountId));
        return Task.FromResult(ClaimWorks);
    }

    public Task<Result<Done>> SaveAsync(SignupRequestRecord request, NewSignupAccount? account, CancellationToken cancellationToken)
    {
        if (SaveRefusals.TryDequeue(out var refusal))
        {
            Steps.Add("save:refused");
            if (refusal == SignupErrors.ReceiptTaken && Twin is { } twin) Requests[request.ReceiptHash] = twin;
            return Task.FromResult<Result<Done>>(refusal);
        }

        Steps.Add("save");
        (stagedRequest, stagedAccount) = (request, account);
        return Task.FromResult(Done.Success);
    }

    // IParticipantArrival
    public Task ArrivedAsync(TenantId tenantId, IReadOnlyCollection<UserId> userIds, CancellationToken cancellationToken)
    {
        Steps.Add("arrived");
        Arrived.AddRange(userIds.Select(userId => userId.Value));
        return Task.CompletedTask;
    }

    // IPasswordRules
    public Task<bool> AcceptsAsync(string password) => Task.FromResult(password.Length >= 6);

    public IReadOnlyList<string> Hash(IReadOnlyList<string> passwords) => passwords.Select(password => "hash:" + password).ToArray();

    public IReadOnlyList<bool> Differ(IReadOnlyList<PasswordCheck> checks) => checks.Select(check => check.Hash != "hash:" + check.Password).ToArray();

    public Task<string> HashAsync(string password, CancellationToken cancellationToken)
    {
        Steps.Add("hash");
        return Task.FromResult("hash:" + password);
    }

    public Task<bool> MatchesAsync(string hash, string password, CancellationToken cancellationToken) => Task.FromResult(hash == "hash:" + password);

    // ILoginAttemptCounter
    public Task<int> IncrementAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken) =>
        Task.FromResult(Attempts[(key, windowStart)] = Attempts.GetValueOrDefault((key, windowStart)) + 1);

    public Task<int> CountAsync(string key, DateTimeOffset windowStart, CancellationToken cancellationToken) =>
        Task.FromResult(Attempts.GetValueOrDefault((key, windowStart)));

    public Task<int> PurgeBeforeAsync(DateTimeOffset cutoff, CancellationToken cancellationToken) => Task.FromResult(0);
}
