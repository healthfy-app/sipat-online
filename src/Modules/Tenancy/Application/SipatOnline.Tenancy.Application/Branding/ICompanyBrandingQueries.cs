using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Branding;

/// <summary>A company's look and what decides how it shows, in one question to the database.</summary>
public interface ICompanyBrandingQueries
{
    Task<CompanyBrandingView?> FindAsync(TenantId companyId, CancellationToken cancellationToken);
}
