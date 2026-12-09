namespace SipatOnline.Identity.Application.Credentials;

public sealed record ResetEmployeePasswordCommand(Guid UserId, string? NewPassword);
