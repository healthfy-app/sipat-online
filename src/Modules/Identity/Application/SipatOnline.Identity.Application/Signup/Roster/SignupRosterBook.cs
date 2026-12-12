namespace SipatOnline.Identity.Application.Signup.Roster;

/// <summary>
/// What a sheet is merged with: the list as it is (by registration), the active units and sectors (by their name key),
/// and who of the company already has each registration or login.
/// </summary>
public sealed record SignupRosterBook(IReadOnlyDictionary<string, SignupRosterEntry> Lines, IReadOnlyDictionary<string, Guid> Units, IReadOnlyDictionary<string, Guid> Sectors,
    IReadOnlyDictionary<string, Guid> ByRegistration, IReadOnlyDictionary<string, Guid> ByLogin);
