namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// The form someone sent, by a link's key or, without one, by the door of the login page (<c>Door</c>). The receipt is
/// drawn by the device and says it is the same person when the form is sent again; the address counts the refusals.
/// </summary>
public sealed record RegisterSignupCommand(string? Key, string? Receipt, string? Name, string? Registration, string? Email, string? Phone,
    Guid? UnitId, Guid? SectorId, string? Password, string? PictureBase64, bool Door, string Address);
