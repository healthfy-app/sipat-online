namespace SipatOnline.Identity.Application.Signup.Roster;

public sealed record SignupRosterLine(Guid Id, string Name, string Registration, string? Unit, string? Sector, DateTimeOffset? ClaimedAt);
