using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Import;

/// <summary>Someone new as the sheet saves them: their account, their password as it is kept, and the role they get.</summary>
public sealed record NewAccount(NewParticipant Person, string PasswordHash, Guid RoleId);
