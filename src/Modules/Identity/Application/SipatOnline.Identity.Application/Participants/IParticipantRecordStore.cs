using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Participants;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The participants' records of a company as the forms change them: the registration, contact, unit and sector. Each
/// change is saved at once, in the transaction of whoever asks.
/// </summary>
public interface IParticipantRecordStore
{
    /// <summary>The record of someone of the company; null when they are not of it.</summary>
    Task<ParticipantProfile?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>
    /// The ones of these people within the scope, with their level and where they are, held until the end of the transaction:
    /// nobody moves them in the meantime.
    /// </summary>
    Task<IReadOnlyList<PlacedPerson>> HoldAsync(
        TenantId tenantId,
        PeopleScope scope,
        IReadOnlyCollection<Guid> userIds,
        CancellationToken cancellationToken);

    /// <summary>Whether someone else of the company has the registration number.</summary>
    Task<bool> RegistrationTakenAsync(TenantId tenantId, Guid userId, string registrationNumber, CancellationToken cancellationToken);

    /// <summary>Whether the unit is one of the company's in use.</summary>
    Task<bool> UnitListedAsync(TenantId tenantId, Guid unitId, CancellationToken cancellationToken);

    /// <summary>Whether the sector is one of the company's in use and, when <paramref name="units"/> come, of one of them.</summary>
    Task<bool> SectorOfferedAsync(
        TenantId tenantId,
        IReadOnlyCollection<Guid>? units,
        Guid sectorId,
        CancellationToken cancellationToken);

    /// <summary>
    /// Replaces the record of someone of the company: an empty field clears. Where they are now in a unit and a sector,
    /// that sector becomes one of that unit.
    /// </summary>
    Task ChangeAsync(TenantId tenantId, ParticipantProfile record, CancellationToken cancellationToken);

    /// <summary>
    /// Puts these people of the company in the unit, or the sector, given; null takes it off. Where each one is now in a
    /// unit and a sector, that sector becomes one of that unit.
    /// </summary>
    Task PlaceAsync(TenantId tenantId, IReadOnlyCollection<Guid> userIds, PlacementField field, Guid? valueId, CancellationToken cancellationToken);
}
