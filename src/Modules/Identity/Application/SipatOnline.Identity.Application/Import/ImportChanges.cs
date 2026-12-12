using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Import;

/// <summary>
/// What a sheet saves, at once: the units and sectors it adds (created <c>At</c>), the people whose record it changed,
/// the passwords that became theirs and the people it creates.
/// </summary>
public sealed record ImportChanges(
    TenantId Tenant,
    DateTimeOffset At,
    IReadOnlyList<CatalogAddition> Units,
    IReadOnlyList<CatalogAddition> Sectors,
    IReadOnlyList<ImportPerson> Changed,
    IReadOnlyList<PasswordReset> Passwords,
    IReadOnlyList<NewAccount> Accounts);
