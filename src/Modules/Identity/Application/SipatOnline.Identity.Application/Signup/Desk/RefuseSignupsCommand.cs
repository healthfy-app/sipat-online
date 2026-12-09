namespace SipatOnline.Identity.Application.Signup.Desk;

public sealed record RefuseSignupsCommand(IReadOnlyList<Guid>? Ids);
