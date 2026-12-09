namespace SipatOnline.Identity.Application.Sessions;

/// <param name="Host">The address the login was typed at: each address counts the tries of each login apart.</param>
public sealed record SignInOperatorCommand(string Host, string? LoginIdentifier, string? Password);
