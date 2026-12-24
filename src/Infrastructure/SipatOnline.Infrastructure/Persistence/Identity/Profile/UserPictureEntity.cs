namespace SipatOnline.Infrastructure.Persistence.Identity.Profile;

/// <summary>
/// The profile picture a person chose: a small JPEG without metadata. Apart from the user, so reading a user never
/// carries it. It is the person's, not of any one place: wherever their name shows beside a picture, it is this one.
/// </summary>
public sealed class UserPictureEntity
{
    public Guid UserId { get; set; }

    public Guid? TenantId { get; set; }

    public byte[] Data { get; set; } = [];

    public string Version { get; set; } = string.Empty;

    public DateTimeOffset UpdatedAt { get; set; }
}
