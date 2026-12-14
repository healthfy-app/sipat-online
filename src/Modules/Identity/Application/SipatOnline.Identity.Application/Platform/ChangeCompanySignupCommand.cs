namespace SipatOnline.Identity.Application.Platform;

public sealed record ChangeCompanySignupCommand(Guid CompanyId, bool Enabled);
