namespace SipatOnline.Learning.Domain.Audiences;

/// <summary>
/// The active people of a company as an audience finds them: who receives, and who is left out only for having no unit or
/// no sector. The numbers said before publishing are how many there are in each.
/// </summary>
public sealed record AudiencePeople(IReadOnlyList<PlacedPerson> Receiving, IReadOnlyList<PlacedPerson> LeftOutUnplaced)
{
    public AudienceCount Count => new(Receiving.Count, LeftOutUnplaced.Count);

    public static AudiencePeople Of(TrainingAudience audience, IEnumerable<PlacedPerson> people)
    {
        var found = people.ToLookup(person => audience.Includes(person.UnitId, person.SectorId));
        return new AudiencePeople([.. found[true]], [.. found[false].Where(person => person.UnitId is null || person.SectorId is null)]);
    }
}
