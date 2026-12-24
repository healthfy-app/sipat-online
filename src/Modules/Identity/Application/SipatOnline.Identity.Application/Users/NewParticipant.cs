using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Users;

/// <summary>Someone new in the company, by the HR sheet or by the signup: their account and what was said of them. The password goes apart.</summary>
public sealed record NewParticipant(User Account, string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId);
