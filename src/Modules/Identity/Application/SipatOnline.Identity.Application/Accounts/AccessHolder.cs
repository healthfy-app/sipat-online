namespace SipatOnline.Identity.Application.Accounts;

/// <summary>Someone of the company whose access is about to change, and whether they administer it.</summary>
public sealed record AccessHolder(Guid Id, bool Administers);
