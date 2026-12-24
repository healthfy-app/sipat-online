namespace SipatOnline.Infrastructure.Persistence.Learning.Audiences;

/// <summary>
/// One group a training is for: a unit, narrowed or not to a sector of it; or a sector in every unit. A training with
/// no group is for the whole company.
/// </summary>
public sealed class SipatEventTargetEntity
{
    public Guid Id { get; set; }

    public Guid SipatEventId { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }
}
