namespace SipatOnline.Infrastructure.Persistence.Identity.Profile;

/// <summary>
/// The character a person chose in "Editar avatar": one of the library, by its name (the Identity module knows which there
/// are). Apart from the user, as the picture is. It shows beside their name in the games ranking.
/// </summary>
public sealed class UserAvatarEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string Look { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}
