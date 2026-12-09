using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The participant's account someone gets when the signup lets them in at once, with the picture they sent.</summary>
public sealed record NewSignupAccount(Guid TenantId, LoginIdentifier Login, string Name, string PasswordHash, DateTimeOffset CreatedAt,
    string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId, byte[]? Picture);
