using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.Audiences;

public static class AudienceReach
{
    /// <summary>Whether a training with this audience is theirs to change: every group of it is a unit they reach.</summary>
    public static bool Owns(this CompanyReach reach, TrainingAudience audience) => reach.Owns(audience.Targets.Select(target => target.UnitId).ToArray());

    /// <summary>
    /// The groups of an audience as who asks may read them: a coordinator reads only their own units of one that has others,
    /// which says nothing about who else it is for.
    /// </summary>
    public static IReadOnlyList<AudienceTarget> Read(this CompanyReach reach, IReadOnlyList<AudienceTarget> targets) =>
        reach.WholeCompany ? targets : targets.Where(target => target.UnitId is { } unit && reach.Covers(unit)).ToArray();
}
