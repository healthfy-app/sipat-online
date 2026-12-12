namespace SipatOnline.Identity.Application.Accounts;

/// <summary>Someone left as they were, and why.</summary>
public sealed record KeptAccount(Guid Id, string Name, string Reason);
