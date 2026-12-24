using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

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
    /// looked. Past <see cref="SignupGuard.MissLimit"/> the list lets nobody in by itself by this link: whoever tries one
    /// registration after the other has that many tries, and then finds a person.
    /// </summary>
    public int Misses { get; set; }

    public DateTimeOffset ExpiresAt { get; set; }

    public bool IsOpen { get; set; } = true;

    public SignupField Registration { get; set; }

    public SignupField Email { get; set; }

    public SignupField Phone { get; set; }

    public SignupField Picture { get; set; }

    /// <summary>
    /// The login page's own way in, one for each company, with no key to hand out: whoever opens the company's address can
    /// ask to come in, and waits for a person, whatever the HR list says (SignupDoor, in the Identity module).
    /// </summary>
    public bool AtLogin { get; set; }

    /// <summary>The form asks the unit and the sector, showing the ones the company has. Only the login page's way in can leave it out.</summary>
    public bool AskPlace { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    public Guid CreatedBy { get; set; }
}
