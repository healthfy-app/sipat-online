using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Registry;

namespace SipatOnline.Identity.Application.Registry;

/// <summary>A collaborator with access, and where they are.</summary>
public sealed record RegistryPerson(Guid PersonId, string Person, string Login, string? Unit, string? Sector)
{
    public static ColumnOrder<RegistryPersonColumn> ByName { get; } = new(RegistryPersonColumn.Name, false);
}
