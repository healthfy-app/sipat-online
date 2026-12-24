namespace SipatOnline.Identity.Contracts;

/// <summary>A new password waiting to be chosen by who has the key.</summary>
/// <param name="CompanyId">The company or the partner the account is of.</param>
/// <param name="Email">Where the link goes: the e-mail of the account or, without one, the login when it is an e-mail.</param>
/// <param name="ValidFor">How long the key works, from now.</param>
public sealed record PasswordReset(Guid AccountId, Guid CompanyId, string Name, string Email, string Key, TimeSpan ValidFor);
