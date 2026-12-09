namespace SipatOnline.Identity.Application.Signup.Desk;

/// <summary>A line of the HR list as the alerts read it: the name the company wrote, and who already used it.</summary>
public sealed record SignupRosterMatch(string Name, Guid? UserId);
