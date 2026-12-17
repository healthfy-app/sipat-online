namespace SipatOnline.Tenancy.Application.Companies;

public interface ICompanyFeatureQueries
{
    /// <summary>The switches of the company; null when there is none with this id.</summary>
    Task<CompanyFeatures?> FindAsync(Guid companyId, CancellationToken cancellationToken);
}
