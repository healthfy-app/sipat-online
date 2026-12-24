namespace SipatOnline.Identity.Infrastructure.Seeds;

/// <summary>An account the settings name.</summary>
/// <param name="Who">What it is, for the message that stops the start.</param>
/// <param name="CompanyId">Null for an account of the operation, which is of no company.</param>
public sealed record SeededAccount(string Who, Guid? CompanyId, string? Login, string? Name, string Password, string Role);
