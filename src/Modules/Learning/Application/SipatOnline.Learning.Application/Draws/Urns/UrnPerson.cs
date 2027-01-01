using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws.Urns;

/// <summary>
/// Someone in an urn, as its list shows them: where they are, the days they finished and their chances. Who is not active
/// any more stays in the urn of a draw that started, without a name.
/// </summary>
public sealed record UrnPerson(Guid PersonId, string Person, string? Unit, string? Sector, int DaysDone, int Chances, bool IsActive)
{
    public static UrnPerson Of(DrawEntry entry, DrawPerson? person) => person is null
        ? new(entry.PersonId, DrawWords.Gone, null, null, entry.DaysDone, entry.Chances, IsActive: false)
        : new(entry.PersonId, person.Name, person.UnitName, person.SectorName, entry.DaysDone, entry.Chances, IsActive: true);
}
