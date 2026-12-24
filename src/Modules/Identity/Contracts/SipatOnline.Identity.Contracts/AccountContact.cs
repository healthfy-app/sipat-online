namespace SipatOnline.Identity.Contracts;

/// <summary>Who an account is of, what they sign in with and the e-mail written on it, if there is one.</summary>
public sealed record AccountContact(string Name, string Login, string? Email);
