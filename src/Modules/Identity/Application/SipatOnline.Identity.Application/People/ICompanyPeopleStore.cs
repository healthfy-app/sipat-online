using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.People;

/// <summary>The people of a company as the rules about them need them: who they are, their level and their unit.</summary>
public interface ICompanyPeopleStore
{
    /// <summary>Someone of the company; null when they are not of it.</summary>
    Task<PersonStanding?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The ones of these people who are of the company.</summary>
    Task<IReadOnlyList<PersonStanding>> FindManyAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);
}
