using SipatOnline.Identity.Domain.Signup.Roster;

namespace SipatOnline.Identity.Endpoints.Signup;

public sealed record SignupRosterRequest(bool DryRun, IReadOnlyList<SignupRosterRow>? Rows);
