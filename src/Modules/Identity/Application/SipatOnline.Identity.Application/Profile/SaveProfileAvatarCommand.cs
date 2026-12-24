using SipatOnline.Identity.Domain.Profile;

namespace SipatOnline.Identity.Application.Profile;

/// <summary><c>Look</c>: the name of the character of the library (<see cref="AvatarLooks"/>).</summary>
public sealed record SaveProfileAvatarCommand(string? Look);
