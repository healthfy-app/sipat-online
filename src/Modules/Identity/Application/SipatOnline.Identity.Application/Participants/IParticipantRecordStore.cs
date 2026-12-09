using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Participants;

/// <summary>
/// The participants' records of a company as the forms change them: the registration, contact, unit and sector. What it
/// changes is kept in the request and saved by <see cref="SaveAsync"/>.
/// </summary>
public interface IParticipantRecordStore
{
    /// <summary>The record of someone of the company, kept to be changed by <see cref="Change"/>; null when they are not of it.</summary>
    Task<ParticipantProfile?> FindAsync(TenantId tenantId, Guid userId, CancellationToken cancellationToken);

    /// <summary>The ones of these people within the scope, with their level, kept to be moved by <see cref="Place"/>.</summary>
    Task<IReadOnlyList<PlacedPerson>> PlacedAsync(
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

    /// <summary>Replaces the record <see cref="FindAsync"/> read: an empty field clears.</summary>
    void Change(ParticipantProfile record);

    /// <summary>Puts the people <see cref="PlacedAsync"/> read in the unit, or the sector, given; null takes it off.</summary>
    void Place(IReadOnlyCollection<Guid> userIds, PlacementField field, Guid? valueId);

    /// <summary>Saves what was changed and, wherever a person is now in a unit and a sector, makes that sector one of that unit.</summary>
    Task SaveAsync(TenantId tenantId, CancellationToken cancellationToken);
}
