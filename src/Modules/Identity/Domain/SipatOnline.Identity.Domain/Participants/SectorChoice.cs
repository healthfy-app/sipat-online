using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Participants;

/// <summary>Where a sector may be chosen from: the whole company, or the units of a coordinator (only the one given, when one is).</summary>
public static class SectorChoice
{
    public static IReadOnlyCollection<Guid>? Units(CompanyReach reach, Guid? unitId) =>
        reach.Units is not { } reached ? null : unitId is { } unit ? [unit] : reached;
}
