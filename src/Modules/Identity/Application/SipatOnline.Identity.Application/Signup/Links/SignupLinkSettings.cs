namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>What the company says a link is: its name, place, places, date and what its form asks.</summary>
public sealed record SignupLinkSettings(string? Name, Guid? UnitId, Guid? SectorId, bool RosterOnly, int MaxPeople, DateTimeOffset ExpiresAt, bool IsOpen,
    string? Registration, string? Email, string? Phone, string? Picture, bool Instant = false, bool Direct = false);
