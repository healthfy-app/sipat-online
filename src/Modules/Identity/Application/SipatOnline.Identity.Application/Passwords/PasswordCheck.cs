namespace SipatOnline.Identity.Application.Passwords;

/// <summary>A password, and the one kept for the person (null: they have none) to tell whether it is already theirs.</summary>
public sealed record PasswordCheck(string? Hash, string Password);
