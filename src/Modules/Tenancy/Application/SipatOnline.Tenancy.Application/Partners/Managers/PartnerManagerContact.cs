namespace SipatOnline.Tenancy.Application.Partners.Managers;

/// <summary>Someone who manages a partner: who they are, what they sign in with and their e-mail, if it is written.</summary>
public sealed record PartnerManagerContact(string Name, string Login, string? Email);
