namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The look of a company, read and saved.</summary>
public interface ICompanyAppearanceStore
{
    /// <summary>The company's look today; null when it is not there or is turned off.</summary>
    Task<CompanyAppearance?> FindAsync(Guid companyId, CancellationToken cancellationToken);

    Task SaveAsync(CompanyAppearanceChange change, CancellationToken cancellationToken);
}
