namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>How many are on the HR list, and how many of them already got in by it.</summary>
public sealed record SignupRosterCount(int Total, int Claimed);
