namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>
/// A unit someone coordinates. Who has at least one is a coordinator: it is kept nowhere else, so there is nothing to
/// disagree with it. It goes with the person and with the unit.
/// </summary>
public sealed class UnitCoordinatorEntity
{
    public Guid UserId { get; set; }

    public Guid UnitId { get; set; }

    public Guid TenantId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>Who delegated it.</summary>
    public Guid? CreatedBy { get; set; }
}
