using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Domain.Tenants;

/// <summary>What a tenant is to SIPAT Online, as it was kept: a company sold directly or by a partner, or a partner; and its registration, always there for a partner.</summary>
public sealed record TenantRole(TenantKind Kind = TenantKind.Company, TenantId? PartnerId = null, string? Cnpj = null);
