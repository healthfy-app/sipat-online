namespace SipatOnline.Identity.Application.Import;

/// <summary>What a company requires of each new person, besides the name.</summary>
public sealed record RequiredProfileFields(bool RequireRegistration, bool RequireEmail, bool RequirePhone, bool RequireUnit, bool RequireSector);
