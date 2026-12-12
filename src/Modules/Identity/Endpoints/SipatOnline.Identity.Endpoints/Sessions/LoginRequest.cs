namespace SipatOnline.Identity.Endpoints.Sessions;

public sealed record LoginRequest(string? LoginIdentifier, string? Password);
