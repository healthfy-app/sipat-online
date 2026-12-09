namespace SipatOnline.Identity.Application.Signup;

/// <summary>A line of the HR list: the name, the unit and the sector the company gave, and who took the line (<c>UserId</c>).</summary>
public sealed record SignupRosterLine(Guid Id, string Name, Guid? UnitId, Guid? SectorId, Guid? UserId);
