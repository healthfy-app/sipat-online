namespace SipatOnline.Identity.Application.Signup;

/// <summary>What a request keeps of who waits for the company: the account is made of it when someone lets them in.</summary>
public sealed record SignupWaitingData(string Name, string NameKey, string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId,
    string Login, string NormalizedLogin, bool LoginGenerated, string PasswordHash, byte[]? Picture, string? PictureVersion);
