using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The people of one company with how far each went in their trainings; null when the company does not exist.</summary>
public interface IPlatformEmployeeQueries
{
    Task<PlatformCompanyEmployeePage?> PageAsync(PlatformEmployeeSearch search, CancellationToken cancellationToken);
}
