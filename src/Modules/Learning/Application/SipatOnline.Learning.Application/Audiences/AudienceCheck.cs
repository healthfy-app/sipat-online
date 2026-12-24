using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Audiences;

namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// Why these groups cannot be a training's, or null: too many of them, or a unit or sector being brought in that is
/// not an active one of the company. One the training already named stays even if it was put away since.
/// </summary>
public sealed class AudienceCheck(ITrainingAudiences audiences)
{
    public async Task<DomainError?> RefuseAsync(Guid tenantId, IReadOnlyCollection<AudienceTarget> wanted, TrainingAudience before, CancellationToken token)
    {
        if (wanted.Count > AudienceRules.MaximumTargets)
            return AudienceErrors.TooManyGroups;
        var newUnits = AudienceRules.NewUnits(wanted, before);
        if (newUnits.Length > 0 && await audiences.ActiveUnitsAsync(tenantId, newUnits, token) != newUnits.Length)
            return AudienceErrors.UnitInvalid;
        var newSectors = AudienceRules.NewSectors(wanted, before);
        return newSectors.Length > 0 && await audiences.ActiveSectorsAsync(tenantId, newSectors, token) != newSectors.Length
            ? AudienceErrors.SectorInvalid
            : null;
    }
}
