using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>A collaborator, and where they are: a line of a list of people that says nothing else of them.</summary>
public sealed record PersonInPlace(Guid PersonId, string Person, string Login, string? Unit, string? Sector)
{
    public static ColumnOrder<PersonInPlaceColumn> ByName { get; } = new(PersonInPlaceColumn.Name, false);
}
