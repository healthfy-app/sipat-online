namespace SipatOnline.Identity.Application.Passwords;

/// <summary>Someone at the login page says they forgot the password of this login.</summary>
public sealed record ForgotPasswordCommand(string Host, string? LoginIdentifier);
