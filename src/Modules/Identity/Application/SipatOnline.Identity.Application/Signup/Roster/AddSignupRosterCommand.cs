using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary><c>DryRun</c>: says what the sheet would do, and changes nothing.</summary>
public sealed record AddSignupRosterCommand(bool DryRun, IReadOnlyList<SignupRosterRow>? Rows);
