using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.People;

/// <summary>Someone of a company: their account, level and unit, as the rules about them need them.</summary>
public sealed record PersonStanding(
    TenantId Tenant,
    Guid Id,
    string Name,
    Guid? UnitId,
    CompanyLevel Level,
    bool IsActive,
    string Login,
    string NormalizedLogin);
