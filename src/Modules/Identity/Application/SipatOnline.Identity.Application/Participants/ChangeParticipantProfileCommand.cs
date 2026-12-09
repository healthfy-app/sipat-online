namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The form of one participant: every field is replaced, so an empty one clears. Unit and sector must be active ones of
/// the company, unless the person already has it.
/// </summary>
public sealed record ChangeParticipantProfileCommand(
    Guid UserId,
    string? RegistrationNumber,
    string? Email,
    string? Phone,
    Guid? UnitId,
    Guid? SectorId);
