namespace SipatOnline.Tenancy.Endpoints.Partners;

/// <summary>A new partner and its first manager, as the operation fills them in.</summary>
public sealed record CreatePartnerRequest(string? Key, string? Name, string? Cnpj, PartnerManagerRequest? Manager);
