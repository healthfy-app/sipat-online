using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Infrastructure.Signup;

/// <summary>What a link asks of who signs up: nothing, something they may leave empty, or something they must give.</summary>
public enum SignupField
{
    None = 0,
    Optional = 1,
    Required = 2
}

/// <summary>
/// Who may ask to come in by a link: anyone who has it (<see cref="Approval"/>), or only who is on the HR list
/// (<see cref="RosterOnly"/>). Asking is not coming in: see <see cref="SignupLinkEntity.Instant"/>.
/// </summary>
public enum SignupGate
{
    Approval = 0,
    RosterOnly = 1,

    /// <summary>Whoever has the link (or opens the login page, for its door) is in at once, with the name, login and password they give: nobody looks. Only the company's administration sets it.</summary>
    Direct = 2
}

public enum SignupStatus
{
    Pending = 0,
    Approved = 1,
    Refused = 2
}

/// <summary>
/// An address the company hands out for its people to sign up by themselves. One link serves many people, until its
/// date or its places run out, or until someone closes it or changes its key.
/// </summary>
public sealed class SignupLinkEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The key is looked up by its hash, so what is in the table opens nothing.</summary>
    public string KeyHash { get; set; } = string.Empty;

    /// <summary>The key sealed by the application, for the company to see and copy it again.</summary>
    public string KeySealed { get; set; } = string.Empty;

    public DateTimeOffset KeyChangedAt { get; set; }

    /// <summary>Everyone who signs up by this link is of this unit (and sector); null: the person says it.</summary>
    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }

    public SignupGate Gate { get; set; }

    /// <summary>
    /// Who is on the HR list as they said is in at once, without anyone looking. Off unless the company turns it on: a
    /// colleague's name and registration are not a secret. The link that lets in whoever has it is <see cref="SignupGate.Direct"/>.
    /// </summary>
    public bool Instant { get; set; }

    public int MaxPeople { get; set; }

    /// <summary>Who signed up by it and was not refused. Counted in the same statement that checks there is room.</summary>
    public int UsedCount { get; set; }

    /// <summary>
    /// How many gave a name and a registration that are not together on the HR list, since someone of the company last
    /// looked. Past <see cref="MissLimit"/> the list lets nobody in by itself by this link: whoever tries one registration
    /// after the other has that many tries, and then finds a person.
    /// </summary>
    public int Misses { get; set; }

    /// <summary>Enough for the slips of who really works there, few enough for nobody to guess their way in.</summary>
    public static int MissLimit(int maxPeople) => Math.Clamp(maxPeople / 4, 40, 200);

    public DateTimeOffset ExpiresAt { get; set; }

    public bool IsOpen { get; set; } = true;

    public SignupField Registration { get; set; }

    public SignupField Email { get; set; }

    public SignupField Phone { get; set; }

    public SignupField Picture { get; set; }

    /// <summary>
    /// The login page's own way in, one for each company, with no key to hand out: whoever opens the company's address can
    /// ask to come in, and waits for a person, whatever the HR list says. See <see cref="SignupDoor"/>.
    /// </summary>
    public bool AtLogin { get; set; }

    /// <summary>The form asks the unit and the sector, showing the ones the company has. Only the login page's way in can leave it out.</summary>
    public bool AskPlace { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }
}

/// <summary>
/// Someone who signed up by a link and is not of the company yet. It is kept apart from the people: it takes no place,
/// signs in nowhere and nobody but who decides sees it. Once decided, what identifies the person is gone from here: the
/// account has it (approved), or nothing does (refused).
/// </summary>
public sealed class SignupRequestEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public Guid? LinkId { get; set; }

    public string LinkName { get; set; } = string.Empty;

    public SignupStatus Status { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>The name without accents or capitals, to find who has the same one.</summary>
    public string NameKey { get; set; } = string.Empty;

    public string? RegistrationNumber { get; set; }

    public string? Email { get; set; }

    public string? Phone { get; set; }

    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }

    public string Login { get; set; } = string.Empty;

    public string NormalizedLogin { get; set; } = string.Empty;

    /// <summary>The login was made from the name (there was no registration), so another may take its place.</summary>
    public bool LoginGenerated { get; set; }

    public string? PasswordHash { get; set; }

    public byte[]? Picture { get; set; }

    public string? PictureVersion { get; set; }

    /// <summary>Hash of what the device drew when it sent the form: the same form sent twice is one person.</summary>
    public string ReceiptHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public DateTimeOffset? DecidedAt { get; set; }

    /// <summary>Who decided; null when it was the HR list.</summary>
    public Guid? DecidedBy { get; set; }

    public Guid? UserId { get; set; }
}

/// <summary>A person the HR said is of the company. Each line lets one person in, once.</summary>
public sealed class SignupRosterEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string RegistrationNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? UserId { get; set; }

    public DateTimeOffset? ClaimedAt { get; set; }
}

public sealed class SignupLinkEntityConfiguration : IEntityTypeConfiguration<SignupLinkEntity>
{
    /// <summary>One way in at the login page for each company.</summary>
    public const string DoorIndex = "UX_SignupLinks_Door";

    public void Configure(EntityTypeBuilder<SignupLinkEntity> builder)
    {
        builder.ToTable("SignupLinks", "signup");
        builder.HasKey(link => link.Id);
        builder.Property(link => link.Id).ValueGeneratedNever();
        builder.Property(link => link.Name).HasMaxLength(80).IsRequired();
        builder.Property(link => link.KeyHash).HasMaxLength(64).IsRequired();
        builder.Property(link => link.KeySealed).HasMaxLength(1024).IsRequired();
        builder.Property(link => link.Gate).HasConversion<int>();
        builder.Property(link => link.Registration).HasConversion<int>();
        builder.Property(link => link.Email).HasConversion<int>();
        builder.Property(link => link.Phone).HasConversion<int>();
        builder.Property(link => link.Picture).HasConversion<int>();
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(link => link.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(link => link.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(link => link.KeyHash).IsUnique();
        builder.HasIndex(link => link.TenantId);
        builder.HasIndex(link => link.TenantId, DoorIndex).IsUnique().HasFilter("\"AtLogin\"");
    }
}

public sealed class SignupRequestEntityConfiguration : IEntityTypeConfiguration<SignupRequestEntity>
{
    /// <summary>One waiting request for each login of a company.</summary>
    public const string WaitingLoginIndex = "UX_SignupRequests_Waiting_Login";
    public const string ReceiptIndex = "UX_SignupRequests_Receipt";

    public void Configure(EntityTypeBuilder<SignupRequestEntity> builder)
    {
        builder.ToTable("SignupRequests", "signup");
        builder.HasKey(request => request.Id);
        builder.Property(request => request.Id).ValueGeneratedNever();
        builder.Property(request => request.LinkName).HasMaxLength(80).IsRequired();
        builder.Property(request => request.Status).HasConversion<int>();
        builder.Property(request => request.Name).HasMaxLength(150).IsRequired();
        builder.Property(request => request.NameKey).HasMaxLength(150).IsRequired();
        builder.Property(request => request.RegistrationNumber).HasMaxLength(64);
        builder.Property(request => request.Email).HasMaxLength(256);
        builder.Property(request => request.Phone).HasMaxLength(16);
        builder.Property(request => request.Login).HasMaxLength(128).IsRequired();
        builder.Property(request => request.NormalizedLogin).HasMaxLength(128).IsRequired();
        builder.Property(request => request.PasswordHash).HasMaxLength(512);
        builder.Property(request => request.PictureVersion).HasMaxLength(16);
        builder.Property(request => request.ReceiptHash).HasMaxLength(64).IsRequired();
        builder.HasOne<SignupLinkEntity>().WithMany().HasForeignKey(request => request.LinkId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(request => request.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(request => request.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(request => request.ReceiptHash).IsUnique().HasDatabaseName(ReceiptIndex);
        builder.HasIndex(request => new { request.TenantId, request.NormalizedLogin }).IsUnique().HasFilter("\"Status\" = 0").HasDatabaseName(WaitingLoginIndex);
        builder.HasIndex(request => new { request.TenantId, request.Status, request.CreatedAt });
    }
}

public sealed class SignupRosterEntityConfiguration : IEntityTypeConfiguration<SignupRosterEntity>
{
    public void Configure(EntityTypeBuilder<SignupRosterEntity> builder)
    {
        builder.ToTable("SignupRoster", "signup");
        builder.HasKey(line => line.Id);
        builder.Property(line => line.Id).ValueGeneratedNever();
        builder.Property(line => line.RegistrationNumber).HasMaxLength(64).IsRequired();
        builder.Property(line => line.Name).HasMaxLength(150).IsRequired();
        builder.HasOne<CompanyUnitEntity>().WithMany().HasForeignKey(line => line.UnitId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasOne<CompanySectorEntity>().WithMany().HasForeignKey(line => line.SectorId).OnDelete(DeleteBehavior.SetNull).IsRequired(false);
        builder.HasIndex(line => new { line.TenantId, line.RegistrationNumber }).IsUnique();
    }
}
