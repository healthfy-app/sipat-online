namespace SipatOnline.Identity.Application.Import;

/// <summary>A line about someone new: their account, the password of the line and what the screen shows of them.</summary>
public sealed record LineCreated(NewParticipant Account, string Password, ImportCredential Credential) : LineOutcome;
