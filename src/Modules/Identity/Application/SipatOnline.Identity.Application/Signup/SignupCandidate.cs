using SipatOnline.Identity.Domain.Signup.Roster;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>
/// Someone the form let through: who they are, their line of the HR list when the name and the registration are on it
/// together (<c>Known</c>), whether they missed the list (<c>Missed</c>), and the login they gave (none: one is made from the name).
/// </summary>
public sealed record SignupCandidate(SignupPerson Person, ListedPerson? Known, bool Missed, LoginIdentifier? Login);
