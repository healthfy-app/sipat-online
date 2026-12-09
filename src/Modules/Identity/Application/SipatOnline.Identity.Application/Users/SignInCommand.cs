namespace SipatOnline.Identity.Application.Users;

public sealed record SignInCommand(string? LoginIdentifier, string? Password);
