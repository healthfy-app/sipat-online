namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>
/// Someone waiting, as who decides sees them. <c>Alerts</c> is what does not match what the company knows:
/// <c>off_list</c> (there is a list and the registration is not on it), <c>other_name</c> (it is on the list under another
/// name), <c>claimed</c> (its line was already used), <c>taken</c> (a collaborator already has this login), <c>same_name</c>
/// (a collaborator has this very name). <c>AtLogin</c>: asked at the login page, without a key. <c>PictureVersion</c>: null
/// without a picture, which is asked for apart.
/// </summary>
public sealed record SignupWaiting(Guid Id, string Name, string? Registration, string? Email, string? Phone, Guid? UnitId, string? Unit, Guid? SectorId, string? Sector,
    string Login, string Link, DateTimeOffset CreatedAt, string? PictureVersion, IReadOnlyList<string> Alerts, string? ListName, bool AtLogin);
