namespace SipatOnline.Identity.Application.Accounts;

public sealed record DeleteUsersCommand(IReadOnlyList<Guid>? UserIds);
