namespace SipatOnline.Sipats.Application.Sipats;

/// <summary>One group a training is for: a unit, narrowed or not to one of its sectors, or (no unit) a sector in every unit.</summary>
public sealed record SipatEventTarget(Guid? UnitId, Guid? SectorId);

/// <summary>
/// Who a training being created is for, saved with it: the groups marked (none of them is the whole company) or the same
/// as another training of the company. Nothing said is accepted only from a company without units: a training is never
/// born for everyone by accident.
/// </summary>
public sealed record SipatEventAudience(IReadOnlyList<SipatEventTarget>? Targets, Guid? SameAs)
{
    /// <summary>Said out loud: the whole company.</summary>
    public static IReadOnlyList<SipatEventTarget> WholeCompany { get; } = [];
}
