namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary><c>AlreadyIn</c>: lines of people who already have access; they are kept, marked as used.</summary>
public sealed record SignupRosterResult(int Added, int Updated, int Unchanged, int AlreadyIn, IReadOnlyList<SignupRosterRefusal> Refused);
