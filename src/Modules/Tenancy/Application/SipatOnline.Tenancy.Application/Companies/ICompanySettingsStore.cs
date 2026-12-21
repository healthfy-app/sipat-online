using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Where the settings of a company are kept.</summary>
public interface ICompanySettingsStore
{
    Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps what changed, in one save with the audit written before it. A company turned off or on is forgotten by the
    /// address cache at once, so it stops answering, or answers again, on the next request.
    /// </summary>
    Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken);

    /// <summary>
    /// <see cref="SaveAsync"/> for a change the database may refuse: it keeps one demonstration per partner. A second one
    /// (marked, or opened at the same time) is refused with <see cref="Partners.PartnerErrors.DemoExists"/>; inside a
    /// transaction, the caller undoes it by not committing.
    /// </summary>
    async Task<Result<bool>> TrySaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        await SaveAsync(settings, cancellationToken);
        return Result<bool>.Success(true);
    }
}
