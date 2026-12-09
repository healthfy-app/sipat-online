namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The registration, contact, unit and sector of one participant. <c>Moved</c>: after the unit of someone who coordinates
/// others was changed, what they coordinate.
/// </summary>
public sealed record ParticipantProfile(
    Guid Id,
    string? RegistrationNumber,
    string? Email,
    string? Phone,
    Guid? UnitId,
    Guid? SectorId,
    MovedCoordinator? Moved = null);
