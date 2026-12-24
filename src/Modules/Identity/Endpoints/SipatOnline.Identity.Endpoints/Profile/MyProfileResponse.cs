using SipatOnline.Identity.Application.Profile;
using SipatOnline.Identity.Contracts;

namespace SipatOnline.Identity.Endpoints.Profile;

/// <summary>The profile of whoever is signed in, with the address of their picture; null without one.</summary>
public sealed record MyProfileResponse(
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
    string? Avatar)
{
    public static MyProfileResponse Of(MyProfile mine) => new(
        mine.Name, mine.Login, mine.Registration, mine.Email, mine.Phone, mine.Unit, mine.Sector, mine.Company,
        ProfilePictureAddress.Of(mine.Id, mine.PictureVersion), mine.Coordinates, mine.Avatar);
}
