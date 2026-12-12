namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>What merging a sheet does to the list: the lines it changes and the ones it adds.</summary>
public sealed record SignupRosterChanges(SignupRosterResult Result, IReadOnlyList<SignupRosterEntry> Changed, IReadOnlyList<SignupRosterEntry> Added);
