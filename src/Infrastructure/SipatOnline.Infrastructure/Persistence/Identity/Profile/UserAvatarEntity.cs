namespace SipatOnline.Infrastructure.Persistence.Identity.Profile;

/// <summary>
/// The character a person made in "Editar avatar", by its name (the Identity module knows how a name is written). Apart from
/// the user, as the picture is. It shows on the podium of the games ranking.
/// </summary>
public sealed class UserAvatarEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public string Look { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}
