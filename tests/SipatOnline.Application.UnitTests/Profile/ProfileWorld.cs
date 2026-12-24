using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Application.UnitTests.Profile;

/// <summary>
/// Whoever is signed in, with the reach given, in a company: their account, the pictures and characters people keep, and
/// what the use cases kept, removed, wrote down and saved, in the order they did it. Its clock moves a second each time
/// it is read, so a moment read twice shows.
/// </summary>
internal sealed class ProfileWorld : ITenantContext, ICurrentActor, IAuditTrail, IApplicationUnitOfWork, IApplicationTransaction,
    IChangePace, IProfileQueries, IPersonalDataQueries, IPersonalDataDocument
{
    /// <summary>The bytes of the Exif block of <see cref="Jpeg"/>, which the cleaning takes out.</summary>
    public const int ExifLength = 8;

    public static readonly DateTimeOffset Start = new(2026, 12, 9, 13, 0, 0, TimeSpan.Zero);
    private readonly List<AuditRecord> audit = [];

    public ProfileWorld(CompanyReach reach, bool inACompany = true)
    {
        CurrentTenantId = inACompany ? TenantId.New() : null;
        UserId = Me.ToString();
        Store = new ProfileStore(this);
        Store.Accounts[Me] = new ProfileOwner(CurrentTenantId);
        var clock = new TickingClock();
        var access = new UserAccess(this, this, new FakeCompanyReach(reach));
        var (audited, lines) = (new AuditedChange(this, this), new AuditLines(this, this, clock));
        var export = new PersonalDataExport(this, this, audited, lines, clock);
        SavePicture = new SaveProfilePicture(this, this, Store, audited, lines, clock);
        RemovePicture = new RemoveProfilePicture(access, Store, audited, lines);
        ReadPicture = new ReadProfilePicture(this, this, this);
        SaveAvatar = new SaveProfileAvatar(this, this, Store, clock);
        GetMine = new GetMyProfile(this, this);
        GetData = new GetPersonalData(export);
        GetDocument = new GetPersonalDataDocument(export, this);
    }

    public TenantId? CurrentTenantId { get; }
    public Guid Me { get; } = Guid.NewGuid();
    public string? UserId { get; set; }
    public bool Operation { get; set; }
    public bool MayChangeNow { get; set; } = true;
    public ProfileStore Store { get; }
    public SaveProfilePicture SavePicture { get; }
    public RemoveProfilePicture RemovePicture { get; }
    public ReadProfilePicture ReadPicture { get; }
    public SaveProfileAvatar SaveAvatar { get; }
    public GetMyProfile GetMine { get; }
    public GetPersonalData GetData { get; }
    public GetPersonalDataDocument GetDocument { get; }
    public IReadOnlyList<AuditRecord> Audit => audit;
    public List<string> Steps { get; } = [];
    public MyProfile? Profile { get; set; }
    public byte[]? Picture { get; set; }
    public (Guid UserId, TenantId? Company)? PictureAsked { get; private set; }
    public PersonalData? Data { get; set; }
    public DateTimeOffset? DataAskedAt { get; private set; }
    public byte[] Document { get; } = [0x25, 0x50, 0x44, 0x46];
    public PersonalData? Rendered { get; private set; }

    /// <summary>A JPEG of 16 by 16 with an Exif block before the image.</summary>
    public static byte[] Jpeg() =>
    [
        0xFF, 0xD8,
        0xFF, 0xE1, 0x00, 0x06, 0x45, 0x78, 0x69, 0x66,
        0xFF, 0xC0, 0x00, 0x0B, 0x08, 0x00, 0x10, 0x00, 0x10, 0x01, 0x01, 0x11, 0x00,
        0xFF, 0xDA, 0x00, 0x08, 0x01, 0x01, 0x00, 0x00, 0x3F, 0x00,
        0x12, 0x34, 0x56,
        0xFF, 0xD9,
    ];

    /// <summary>What the platform keeps of someone, with little in it.</summary>
    public static PersonalData SomeData() => new(
        Start,
        "Empresa",
        new PersonalRegistration("Ana", "ana", null, null, null, null, null, Start),
        false,
        false,
        null,
        null,
        new PersonalTrainings(0, 0, 0, 0, 0, 0),
        [],
        [],
        new PersonalLikes(0, []),
        []);

    /// <summary>Someone else with a picture of this company (or of none).</summary>
    public Guid WithPicture(TenantId? company)
    {
        var person = Guid.NewGuid();
        Store.Pictures[person] = new ProfileOwner(company);
        return person;
    }

    public bool IsInRole(string role) => Operation && role == PlatformRoles.PlatformOperator;

    public bool MayChange(Guid userId) => MayChangeNow;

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

    public Task<MyProfile?> MineAsync(Guid userId, CancellationToken cancellationToken) => Task.FromResult(userId == Me ? Profile : null);

    public Task<byte[]?> PictureAsync(Guid userId, TenantId? company, CancellationToken cancellationToken)
    {
        PictureAsked = (userId, company);
        return Task.FromResult(Picture);
    }

    public Task<PersonalData?> OfAsync(Guid userId, DateTimeOffset generatedAt, CancellationToken cancellationToken)
    {
        DataAskedAt = generatedAt;
        return Task.FromResult(userId == Me ? Data : null);
    }

    public byte[] Render(PersonalData data)
    {
        Rendered = data;
        return Document;
    }

    /// <summary>A clock a second later each time it is read.</summary>
    private sealed class TickingClock : TimeProvider
    {
        private int reads;

        public override DateTimeOffset GetUtcNow() => Start.AddSeconds(reads++);
    }

    /// <summary>The pictures and characters people keep: what was kept, removed, asked and saved.</summary>
    internal sealed class ProfileStore(ProfileWorld world) : IProfileStore
    {
        public Dictionary<Guid, ProfileOwner> Accounts { get; } = [];
        public Dictionary<Guid, ProfileOwner> Pictures { get; } = [];
        public HashSet<Guid> Moderated { get; } = [];
        public List<Guid> ModerationAsked { get; } = [];
        public List<(Guid UserId, TenantId? TenantId, byte[] Picture, string Version, DateTimeOffset At)> KeptPictures { get; } = [];
        public List<(Guid UserId, TenantId? TenantId, string Look, DateTimeOffset At)> KeptAvatars { get; } = [];
        public List<Guid> Removed { get; } = [];

        public Task<ProfileOwner?> AccountAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Accounts.GetValueOrDefault(userId));

        public Task KeepPictureAsync(
            Guid userId,
            TenantId? tenantId,
            byte[] picture,
            string version,
            DateTimeOffset changedAt,
            CancellationToken cancellationToken)
        {
            KeptPictures.Add((userId, tenantId, picture, version, changedAt));
            world.Steps.Add("keep");
            return Task.CompletedTask;
        }

        public Task<ProfileOwner?> FindPictureAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult(Pictures.GetValueOrDefault(userId));

        public Task RemovePictureAsync(Guid userId, CancellationToken cancellationToken)
        {
            Removed.Add(userId);
            world.Steps.Add("remove");
            return Task.CompletedTask;
        }

        public Task<bool> ModeratesAsync(TenantId tenantId, CompanyReach reach, Guid userId, CancellationToken cancellationToken)
        {
            ModerationAsked.Add(userId);
            return Task.FromResult(Moderated.Contains(userId));
        }

        public Task KeepAvatarAsync(Guid userId, TenantId? tenantId, string look, DateTimeOffset changedAt, CancellationToken cancellationToken)
        {
            KeptAvatars.Add((userId, tenantId, look, changedAt));
            world.Steps.Add("keep");
            return Task.CompletedTask;
        }
    }
}
