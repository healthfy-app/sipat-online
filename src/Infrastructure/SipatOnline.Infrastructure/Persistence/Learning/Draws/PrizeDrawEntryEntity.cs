namespace SipatOnline.Infrastructure.Persistence.Learning.Draws;

/// <summary>Someone in the urn of a draw, as it was fixed when the draw started.</summary>
public sealed class PrizeDrawEntryEntity
{
    public Guid DrawId { get; set; }

    public Guid ParticipantId { get; set; }

    public Guid TenantId { get; set; }

    public Guid? UnitId { get; set; }

    public int DaysDone { get; set; }

    public int Chances { get; set; }
}
