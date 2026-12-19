namespace SipatOnline.Learning.Application.Draws;

/// <summary>
/// The faces the draw's show passes by before stopping on each winner: the winners and, around them, up to
/// <see cref="Shown"/> people of the urn (the ones with a picture first). The order is shuffled by the draw itself and not
/// by chance, so every screen passes the same faces at the same moment.
/// </summary>
public static class DrawFaces
{
    public const int Shown = 60;

    public static IReadOnlyList<DrawFace> Of(Guid drawId, IReadOnlyCollection<DrawPerson> people, IReadOnlySet<Guid> winners) =>
        people
            .OrderByDescending(person => winners.Contains(person.PersonId)).ThenByDescending(person => person.Picture is not null).ThenBy(person => Place(drawId, person.PersonId))
            .Take(Math.Max(Shown, people.Count(person => winners.Contains(person.PersonId))))
            .OrderBy(person => Place(drawId, person.PersonId))
            .Select(person => new DrawFace(person.PersonId, person.Name, person.UnitName, person.Picture))
            .ToArray();

    /// <summary>A place in the shuffle that depends on the draw and the person only (FNV-1a over both ids): the same on every server and at every look.</summary>
    private static ulong Place(Guid drawId, Guid personId)
    {
        Span<byte> bytes = stackalloc byte[32];
        drawId.TryWriteBytes(bytes);
        personId.TryWriteBytes(bytes[16..]);
        var place = 14695981039346656037UL;
        foreach (var value in bytes) place = (place ^ value) * 1099511628211UL;
        return place;
    }
}
