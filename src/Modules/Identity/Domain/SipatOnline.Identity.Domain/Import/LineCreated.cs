using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Identity.Domain.Import;

/// <summary>A line about someone new: their account, the password of the line and what the screen shows of them.</summary>
public sealed record LineCreated(NewParticipant Person, string Password, ImportCredential Credential) : LineOutcome;
