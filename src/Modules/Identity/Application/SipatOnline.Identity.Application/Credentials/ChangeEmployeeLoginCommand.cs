namespace SipatOnline.Identity.Application.Credentials;

public sealed record ChangeEmployeeLoginCommand(Guid UserId, string? LoginIdentifier);
