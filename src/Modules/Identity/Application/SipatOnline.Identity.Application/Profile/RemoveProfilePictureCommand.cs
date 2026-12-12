namespace SipatOnline.Identity.Application.Profile;

/// <summary><c>UserId</c>: whose picture comes down; none, the one of whoever asks.</summary>
public sealed record RemoveProfilePictureCommand(Guid? UserId);
