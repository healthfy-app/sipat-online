namespace SipatOnline.Identity.Application.Passwords;

/// <summary>An active account of a company, as the recovery of its password sees it.</summary>
/// <param name="HasEmail">An e-mail is written on it, or its login is one: the link goes there.</param>
/// <param name="Administrator">Administrates the company: with no e-mail, only the operation can give it a new password.</param>
public sealed record RecoveryAccount(Guid Id, bool HasEmail, bool Administrator);
