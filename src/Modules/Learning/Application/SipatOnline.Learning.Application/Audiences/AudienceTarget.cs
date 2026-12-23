namespace SipatOnline.Learning.Application.Audiences;

/// <summary>
/// One group a training is for: a unit, narrowed or not to one of its sectors. No sector is the whole unit; no unit
/// is that sector in every unit (the HR of Minas is <c>(Minas, HR)</c>; the HR of the company is <c>(null, HR)</c>).
/// </summary>
public sealed record AudienceTarget(Guid? UnitId, Guid? SectorId)
{
    public bool Includes(Guid? unitId, Guid? sectorId) =>
        (UnitId is null || UnitId == unitId) && (SectorId is null || SectorId == sectorId);
}
