using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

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
