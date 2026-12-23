using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Addresses;

/// <summary>Whose an address is: a company, or a partner that takes care of companies.</summary>
public sealed record HostTenant(TenantId Id, TenantKind Kind);
