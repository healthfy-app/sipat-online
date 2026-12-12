using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>The lists of the company as a page shows them.</summary>
public interface IRegistryQueries
{
    /// <summary>The lists of the company; a coordinator's are only of their units, with the sectors those have and the people of them.</summary>
    Task<CompanyRegistry> LoadAsync(Guid tenant, CompanyReach reach, CancellationToken cancellationToken);

    /// <summary>The collaborators with access who are in a unit or a sector.</summary>
    Task<int> PeopleInAsync(Guid tenant, RegistryKind kind, Guid id, CancellationToken cancellationToken);
}
