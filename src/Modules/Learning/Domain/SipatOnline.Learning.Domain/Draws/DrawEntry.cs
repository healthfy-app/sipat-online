namespace SipatOnline.Learning.Domain.Draws;

/// <summary>Someone in the urn, as it was when the draw started: their unit, the days they had finished and their chances.</summary>
public sealed record DrawEntry(Guid PersonId, Guid? UnitId, int DaysDone, int Chances)
{
    /// <summary>
    /// The unit someone counts for in a draw: who is in its urn, with this <paramref name="entry"/>, the one they were of when
    /// it was fixed, even if they were moved since; who is not, the one they are in <paramref name="now"/>.
    /// </summary>
    public static Guid? UnitOf(DrawEntry? entry, Guid? now) => entry is null ? now : entry.UnitId;
}
