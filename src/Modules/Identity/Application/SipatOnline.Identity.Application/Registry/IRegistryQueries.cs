using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>The lists of the company as a page shows them.</summary>
public interface IRegistryQueries
{
    /// <summary>The lists of the company; a coordinator's are only of their units, with the sectors those have and the people of them.</summary>
    Task<CompanyRegistry> LoadAsync(TenantId tenant, CompanyReach reach, CancellationToken cancellationToken);

    /// <summary>The collaborators with access who are in the scope and in the sector (none: in any), by name: the same people <see cref="LoadAsync"/> counts.</summary>
    Task<Page<RegistryPerson>> PeopleAsync(TenantId tenant, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken);

    /// <summary>How many collaborators with access are in a unit or a sector.</summary>
    Task<int> PeopleInAsync(TenantId tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);
}
