using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>Who uses the lists, in which company, and how far they reach in it.</summary>
public sealed record RegistryCaller(Guid Tenant, CompanyReach Reach);
