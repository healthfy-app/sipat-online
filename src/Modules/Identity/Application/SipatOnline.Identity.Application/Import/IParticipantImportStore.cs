using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The company as the sheet reads it, and where what the sheet changes is saved.</summary>
public interface IParticipantImportStore
{
    /// <summary>Whether the unit is one the company lists and still uses.</summary>
    Task<bool> UnitListedAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>
    /// Everyone of the company and its lists, with the refusal of a line that does not fit worded for whoever imports.
    /// <paramref name="forSaving"/>: the people are kept as they were read, so what the save changes of them is checked
    /// against that and goes in the same transaction.
    /// </summary>
    Task<ImportRoster> LoadAsync(TenantId tenant, CompanyReach reach, bool forSaving, CancellationToken cancellationToken);

    /// <summary>
    /// Why <paramref name="adding"/> more people do not fit, or null. It runs inside the save's transaction and holds the
    /// company until it ends; a refusal forgets what the sheet had planned.
    /// </summary>
    Task<DomainError?> SeatsRefusalAsync(TenantId tenant, int adding, CompanyReach reach, CancellationToken cancellationToken);

    /// <summary>Saves the changes with whatever else the request wrote down. False: nothing was saved, and nothing is kept to save.</summary>
    Task<bool> SaveAsync(ImportChanges changes, CancellationToken cancellationToken);

    /// <summary>Wherever a person is in a unit and a sector, that sector becomes one of that unit.</summary>
    Task LinkPlacedAsync(TenantId tenant, CancellationToken cancellationToken);
}
