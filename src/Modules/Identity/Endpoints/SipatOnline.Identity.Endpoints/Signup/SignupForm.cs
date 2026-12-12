namespace SipatOnline.Identity.Endpoints.Signup;

/// <summary>The form is sent by a link's key or, without one, by the door of the login page (<c>Door</c>).</summary>
public sealed record SignupForm(string? Key, string? Receipt, string? Name, string? Registration, string? Email, string? Phone,
    Guid? UnitId, Guid? SectorId, string? Password, string? PictureBase64, bool Door = false);
