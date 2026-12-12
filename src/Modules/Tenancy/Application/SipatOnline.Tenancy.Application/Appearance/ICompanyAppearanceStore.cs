namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The look of a company, read and saved. Saving takes along the audit written before it, in the same save.</summary>
public interface ICompanyAppearanceStore
{
    /// <summary>The company's look today; null when it is not there or is turned off.</summary>
    Task<CompanyAppearance?> FindAsync(Guid companyId, CancellationToken cancellationToken);

    Task SaveAsync(CompanyAppearanceChange change, CancellationToken cancellationToken);
}
