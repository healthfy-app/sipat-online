namespace SipatOnline.Identity.Application.Profile;

/// <summary>Whose picture was kept, and its version.</summary>
public sealed record SavedPicture(Guid UserId, string Version);
