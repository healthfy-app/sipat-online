using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Who uses the lists, in which company, and how far they reach in it.</summary>
public sealed record RegistryCaller(TenantId Tenant, CompanyReach Reach);
