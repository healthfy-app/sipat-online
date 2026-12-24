using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>A line about someone new: their account, the password of the line and what the screen shows of them.</summary>
public sealed record LineCreated(NewParticipant Person, string Password, ImportCredential Credential) : LineOutcome;
