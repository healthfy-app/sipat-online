namespace SipatOnline.Identity.Application.Users;

public sealed record ChangeUserStatusCommand(Guid UserId, bool IsActive);
