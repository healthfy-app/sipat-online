namespace SipatOnline.Identity.Application.Signup.Roster;

public sealed record ListSignupRosterQuery(string? Search, bool MissingOnly, int Offset);
