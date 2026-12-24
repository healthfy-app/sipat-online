using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

public sealed record ProvisionPlatformUserCommand(Guid CompanyId, ProvisionUserRequest Account);
