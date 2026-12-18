using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Infrastructure;

/// <summary>What <see cref="CompanyAccessCache"/> keeps of a company: its time of use and the name its people know it by.</summary>
public sealed record CachedCompanyAccess(CompanyAccess Access, string Name);
