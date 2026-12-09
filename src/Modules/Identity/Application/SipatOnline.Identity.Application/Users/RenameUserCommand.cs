namespace SipatOnline.Identity.Application.Users;

public sealed record RenameUserCommand(Guid UserId, string? DisplayName);
