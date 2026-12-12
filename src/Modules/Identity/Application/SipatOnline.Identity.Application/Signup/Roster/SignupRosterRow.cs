namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>A line as the HR wrote it. <c>Row</c> is its number in the sheet, to say which one was refused.</summary>
public sealed record SignupRosterRow(int Row, string? Name, string? Registration, string? Unit, string? Sector);
