namespace SipatOnline.Tenancy.Endpoints.Partners;

/// <summary>A manager of a partner: the login, the name and the first password.</summary>
public sealed record PartnerManagerRequest(string? Login, string? Name, string? Password);
