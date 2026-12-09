namespace SipatOnline.Identity.Application.Profile;

/// <summary>Who is signed in, as their own profile page shows it. What the company did not fill in is null.</summary>
/// <param name="Coordinates">The units they coordinate, if any.</param>
public sealed record MyProfile(
    string Name,
    string Login,
    string? Registration,
    string? Email,
    string? Phone,
    string? Unit,
    string? Sector,
    string? Company,
    string? Picture,
    IReadOnlyList<string> Coordinates,
    string? Avatar = null);
