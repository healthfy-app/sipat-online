namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// Who a training is for: the groups marked on it. No group is the whole company. A person is in when they fall in
/// any of the groups, so someone with no unit is never in a training that names units.
/// </summary>
public sealed record TrainingAudience(IReadOnlyList<AudienceTarget> Targets)
{
    public static TrainingAudience Everyone { get; } = new([]);

    public bool IsEveryone => Targets.Count == 0;

    public bool Includes(Guid? unitId, Guid? sectorId) =>
        Targets.Count == 0 || Targets.Any(target => target.Includes(unitId, sectorId));
}
