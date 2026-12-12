namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>A line of the HR list as it is kept, or as it will be. <c>Id</c> is new for a line being added.</summary>
public sealed record SignupRosterEntry(Guid Id, string Registration, string Name, Guid? UnitId, Guid? SectorId, Guid? UserId, DateTimeOffset? ClaimedAt);
