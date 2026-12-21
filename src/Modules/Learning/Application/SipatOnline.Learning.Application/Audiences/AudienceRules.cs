namespace SipatOnline.Learning.Application.Audiences;

/// <summary>What a set of groups may be, before anything is read: at most 500, without repeats or empty ones.</summary>
public static class AudienceRules
{
    public const int MaximumTargets = 500;

    /// <summary>
    /// The groups without repeats, without the ones that name nothing, and without a sector of a unit when the whole
    /// unit is already there (the whole unit says it all).
    /// </summary>
    public static List<AudienceTarget> Tidy(IReadOnlyList<AudienceTarget>? targets)
    {
        var named = (targets ?? []).Where(target => target.UnitId is not null || target.SectorId is not null).Distinct().ToList();
        var wholeUnits = named.Where(target => target.SectorId is null).Select(target => target.UnitId).ToHashSet();
        return named.Where(target => target.SectorId is null || target.UnitId is null || !wholeUnits.Contains(target.UnitId)).ToList();
    }

    /// <summary>The units <paramref name="wanted"/> brings in that <paramref name="before"/> did not name.</summary>
    public static Guid[] NewUnits(IReadOnlyCollection<AudienceTarget> wanted, TrainingAudience before) =>
        wanted.Select(target => target.UnitId).OfType<Guid>().Except(before.Targets.Select(target => target.UnitId).OfType<Guid>()).ToArray();

    /// <summary>The sectors <paramref name="wanted"/> brings in that <paramref name="before"/> did not name.</summary>
    public static Guid[] NewSectors(IReadOnlyCollection<AudienceTarget> wanted, TrainingAudience before) =>
        wanted.Select(target => target.SectorId).OfType<Guid>().Except(before.Targets.Select(target => target.SectorId).OfType<Guid>()).ToArray();

    /// <summary>How many of <paramref name="people"/> the audience reaches, and how many it leaves out only for lack of a unit or a sector.</summary>
    public static AudienceCount Count(TrainingAudience audience, IReadOnlyCollection<PlacedPerson> people) =>
        new(people.Count(person => audience.Includes(person.UnitId, person.SectorId)),
            people.Count(person => !audience.Includes(person.UnitId, person.SectorId) && (person.UnitId is null || person.SectorId is null)));
}
