namespace SipatOnline.Identity.Application.Users;

/// <summary><c>UnitId</c> and <c>Unplaced</c>: only the participants of that unit, or of none (what was chosen at the top of the company's pages).</summary>
public sealed record ListParticipantsRequest(int Offset = 0, int Limit = 50, Guid? UnitId = null, bool Unplaced = false);
