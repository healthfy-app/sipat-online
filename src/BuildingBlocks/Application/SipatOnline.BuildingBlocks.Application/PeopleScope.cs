namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// Which people of a company a page is about: everyone, the ones of some units, or the ones of no unit. Someone with no
/// unit is of none of them, so they are never among the people of a unit.
/// </summary>
public sealed class PeopleScope
{
    private PeopleScope(IReadOnlyCollection<Guid>? units, bool onlyUnplaced)
    {
        Units = units;
        OnlyUnplaced = onlyUnplaced;
    }

    /// <summary>The whole company, with who has no unit.</summary>
    public static PeopleScope Everyone { get; } = new(null, false);

    /// <summary>Only who has no unit.</summary>
    public static PeopleScope Unplaced { get; } = new(null, true);

    /// <summary>The units whose people are in; null when the units do not matter.</summary>
    public IReadOnlyCollection<Guid>? Units { get; }

    public bool OnlyUnplaced { get; }

    public bool IsEveryone => Units is null && !OnlyUnplaced;

    /// <summary>Tells one scope from another, to keep what was computed for each apart.</summary>
    public string Key => OnlyUnplaced ? "unplaced" : Units is null ? "everyone" : string.Join('-', Units.Order().Select(unit => unit.ToString("N")));

    /// <summary>The people of these units; of none, nobody.</summary>
    public static PeopleScope Of(IReadOnlyCollection<Guid> units) => new(units, false);

    /// <summary>What a page asks for in its address: a unit, who has none, or (neither) everyone.</summary>
    public static PeopleScope Asked(Guid? unitId, bool? unplaced) =>
        unplaced == true ? Unplaced : unitId is { } unit ? Of([unit]) : Everyone;

    public bool Includes(Guid? unitId) =>
        OnlyUnplaced ? unitId is null : Units is null || (unitId is { } unit && Units.Contains(unit));
}
