using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.People;

/// <summary>Who administrates, in which company, and how far they reach.</summary>
public sealed record CompanyManager(TenantId Tenant, CompanyReach Reach, Guid? User);
