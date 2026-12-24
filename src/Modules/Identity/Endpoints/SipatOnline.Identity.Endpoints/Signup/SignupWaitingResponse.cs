using SipatOnline.Identity.Application.Signup.Desk;

namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>Someone waiting (<see cref="SignupWaiting"/>), with the address of their picture; null without one.</summary>
public sealed record SignupWaitingResponse(Guid Id, string Name, string? Registration, string? Email, string? Phone, Guid? UnitId, string? Unit, Guid? SectorId,
    string? Sector, string Login, string Link, DateTimeOffset CreatedAt, string? Picture, IReadOnlyList<string> Alerts, string? ListName, bool AtLogin)
{
    public static SignupWaitingResponse Of(SignupWaiting person) => new(person.Id, person.Name, person.Registration, person.Email, person.Phone, person.UnitId,
        person.Unit, person.SectorId, person.Sector, person.Login, person.Link, person.CreatedAt,
        // a new picture has a new address
        person.PictureVersion is { } version ? $"/api/signup/pictures/{person.Id:D}?v={version}" : null,
        person.Alerts, person.ListName, person.AtLogin);
}
