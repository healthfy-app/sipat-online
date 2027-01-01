namespace SipatOnline.Identity.Application.Signup.Roster;

/// <param name="Missing">Only who has not come in yet, or (false) only who has; everyone when it is not said.</param>
public sealed record ListSignupRosterQuery(string? Search, bool? Missing, int Offset);
