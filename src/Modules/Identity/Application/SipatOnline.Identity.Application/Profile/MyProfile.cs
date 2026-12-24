namespace SipatOnline.Identity.Application.Profile;

/// <summary>Who is signed in, as their own profile page shows it. What the company did not fill in is null.</summary>
/// <param name="PictureVersion">The version of the picture they have; null without one.</param>
/// <param name="Coordinates">The units they coordinate, if any.</param>
public sealed record MyProfile(
    Guid Id,
    string Name,
    string Login,
    string? Registration,
    string? Email,
    string? Phone,
    string? Unit,
    string? Sector,
    string? Company,
    string? PictureVersion,
    IReadOnlyList<string> Coordinates,
    string? Avatar = null);
