namespace SipatOnline.Identity.Application.Import;

/// <summary>Someone a line creates, as their account is saved, but for the password.</summary>
public sealed record NewParticipant(
    Guid Id,
    string Login,
    string NormalizedLogin,
    string Name,
    DateTimeOffset CreatedAt,
    string? RegistrationNumber,
    string? Email,
    string? Phone,
    Guid? UnitId,
    Guid? SectorId);
