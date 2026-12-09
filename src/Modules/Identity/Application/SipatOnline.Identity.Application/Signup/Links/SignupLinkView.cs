namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>
/// A link as the company sees it. <c>Key</c> is null when it can no longer be shown: the link works, and changing its key
/// shows a new one. <c>Guarded</c>: too many wrong guesses by it, so the HR list lets nobody in until someone looks.
/// </summary>
public sealed record SignupLinkView(Guid Id, string Name, string? Key, string State, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, int UsedCount, int Waiting,
    DateTimeOffset ExpiresAt, bool IsOpen, string Registration, string Email, string Phone, string Picture, DateTimeOffset CreatedAt, int Misses, bool Guarded, bool Instant, bool Direct);
