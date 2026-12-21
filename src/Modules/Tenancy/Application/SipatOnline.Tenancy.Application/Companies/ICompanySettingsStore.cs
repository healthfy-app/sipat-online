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
    /// The first settings of an address just opened, inside the caller's transaction. The database keeps one demonstration
    /// per partner: when two are opened at the same time, the second is refused with
    /// <see cref="Partners.PartnerErrors.DemoExists"/>, and the caller's transaction is undone by not committing it.
    /// </summary>
    async Task<Result<bool>> SaveBornAsync(CompanySettings settings, CancellationToken cancellationToken)
    {
        await SaveAsync(settings, cancellationToken);
        return Result<bool>.Success(true);
    }
}
