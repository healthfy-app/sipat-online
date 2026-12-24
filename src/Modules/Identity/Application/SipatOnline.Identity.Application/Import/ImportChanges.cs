using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Import;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a sheet saves, at once: the units and sectors it adds, the people whose record it changed, the passwords that
/// became theirs and the people it creates.
/// </summary>
public sealed record ImportChanges(
    TenantId Tenant,
    IReadOnlyList<CatalogAddition> Units,
    IReadOnlyList<CatalogAddition> Sectors,
    IReadOnlyList<ImportPerson> Changed,
    IReadOnlyList<ImportedPassword> Passwords,
    IReadOnlyList<NewAccount> Accounts);
