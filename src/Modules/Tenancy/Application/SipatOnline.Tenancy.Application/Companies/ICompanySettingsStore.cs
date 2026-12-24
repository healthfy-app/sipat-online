using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Companies;

/// <summary>Where the settings of a company are kept.</summary>
public interface ICompanySettingsStore
{
    Task<CompanySettings?> FindAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// The company, held until the end of the transaction, for a change that counts from what it has: of two renewals paid at the
    /// same instant, the second waits here and adds its days to the first's.
    /// </summary>
    Task<CompanySettings?> HoldAsync(Guid companyId, CancellationToken cancellationToken);

    /// <summary>
    /// Keeps what changed. A company turned off or on is forgotten by the address cache as soon as the change is in the
    /// database, so it stops answering, or answers again, on the next request.
    /// </summary>
    Task SaveAsync(CompanySettings settings, CancellationToken cancellationToken);

    /// <summary>
    /// <see cref="SaveAsync"/> for a change the database may refuse: it keeps one demonstration per partner. A second one
    /// (marked, or opened at the same time) is refused with <see cref="Partners.PartnerErrors.DemoExists"/>; inside a
    /// transaction, the caller undoes it by not committing.
    /// </summary>
    async Task<Result<Done>> TrySaveAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        await SaveAsync(settings, cancellationToken);
        return Done.Success;
    }
}
