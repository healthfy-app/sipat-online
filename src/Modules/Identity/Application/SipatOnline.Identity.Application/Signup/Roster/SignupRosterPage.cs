namespace SipatOnline.Identity.Application.Signup.Roster;

public sealed record SignupRosterPage(IReadOnlyList<SignupRosterLine> Items, int Total, int Claimed);
