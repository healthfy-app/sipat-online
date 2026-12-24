using SipatOnline.Tenancy.Domain.Appearance;

namespace SipatOnline.Tenancy.Application.Appearance;

/// <summary>The pictures of an active company, found by its key; null when it is not there, is turned off or has none.</summary>
public interface ICompanyImages
{
    Task<CompanyImage?> FindLogoAsync(string companyKey, CancellationToken cancellationToken);

    Task<CompanyImage?> FindBannerAsync(string companyKey, CancellationToken cancellationToken);
}
