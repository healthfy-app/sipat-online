namespace SipatOnline.Identity.Endpoints.Participants;

/// <summary>The form of one participant: every field is replaced, so an empty one clears.</summary>
public sealed record ChangeProfileRequest(string? RegistrationNumber, string? Email, string? Phone, Guid? UnitId, Guid? SectorId);
