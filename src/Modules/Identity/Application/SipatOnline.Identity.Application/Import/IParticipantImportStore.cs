using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Application.Import;

/// <summary>The company as the sheet reads it, and where what the sheet changes is saved.</summary>
public interface IParticipantImportStore
{
    /// <summary>Whether the unit is one the company lists and still uses.</summary>
    Task<bool> UnitListedAsync(TenantId tenant, Guid unitId, CancellationToken cancellationToken);

    /// <summary>Everyone of the company and its lists, with the refusal of a line that does not fit worded for whoever imports.</summary>
    Task<ImportRoster> LoadAsync(TenantId tenant, CompanyReach reach, CancellationToken cancellationToken);

    /// <summary>
    /// Why <paramref name="adding"/> more people do not fit, or null. It runs inside the save's transaction and holds the
    /// company until it ends.
    /// </summary>
    Task<DomainError?> SeatsRefusalAsync(TenantId tenant, int adding, CompanyReach reach, CancellationToken cancellationToken);

    /// <summary>
    /// Saves the changes and, wherever a person is now in a unit and a sector, makes that sector one of that unit. False
    /// when someone changed since the sheet read them, or took one of its logins: nothing of the sheet may stay then.
    /// </summary>
    Task<bool> SaveAsync(ImportChanges changes, CancellationToken cancellationToken);
}
