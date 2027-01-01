using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Domain.Draws;

/// <summary>How a draw is made: one urn or one per unit, who goes into it, with how many chances, and the units in it (none is the whole company).</summary>
public sealed record DrawTerms(DrawMode Mode, DrawRule Rule, DrawChances Chances, IReadOnlyList<Guid> UnitIds)
{
    /// <summary>How many units one draw reaches.</summary>
    public const int MaximumUnits = 100;

    /// <summary>As asked, with each unit once. A draw by unit says of which ones.</summary>
    public static Result<DrawTerms> Read(DrawMode mode, DrawRule rule, DrawChances chances, IReadOnlyList<Guid>? unitIds)
    {
        var units = (unitIds ?? []).Distinct().ToArray();
        if (mode == DrawMode.Unit && units.Length == 0) return PrizeDrawErrors.UnitsRequired;
        return units.Length > MaximumUnits ? PrizeDrawErrors.UnitsTooMany : Result<DrawTerms>.Success(new DrawTerms(mode, rule, chances, units));
    }

    /// <summary>The people a draw of these units is among: the ones of them, or everyone when there is none.</summary>
    public static PeopleScope ScopeOf(IReadOnlyCollection<Guid> unitIds) => unitIds.Count == 0 ? PeopleScope.Everyone : PeopleScope.Of(unitIds);
}
