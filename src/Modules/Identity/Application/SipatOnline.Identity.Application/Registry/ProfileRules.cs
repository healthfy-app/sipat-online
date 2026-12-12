namespace SipatOnline.Identity.Application.Registry;

public sealed record ProfileRules(bool RequireRegistration, bool RequireEmail, bool RequirePhone, bool RequireUnit, bool RequireSector)
{
    /// <summary>
    /// No participant field is required any more: a person who has a registration, an e-mail, a phone, a unit or a sector
    /// keeps it, and one who has not is never held back for it. What a company once marked stays stored, unused.
    /// </summary>
    public static ProfileRules None { get; } = new(false, false, false, false, false);
}
