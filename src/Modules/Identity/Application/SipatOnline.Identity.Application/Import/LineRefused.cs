namespace SipatOnline.Identity.Application.Import;

/// <summary>A line the sheet does not take, with the login it brought (or would get) and why.</summary>
public sealed record LineRefused(string? Login, string Message) : LineOutcome;
