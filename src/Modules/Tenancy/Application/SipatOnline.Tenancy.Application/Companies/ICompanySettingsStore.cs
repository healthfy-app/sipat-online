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
}
