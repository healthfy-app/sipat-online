using Microsoft.EntityFrameworkCore;

namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>The names of companies by their ids. The row of a company also keeps its pictures, so only the name is read from it.</summary>
public static class CompanyNames
{
    public static Task<Dictionary<Guid, string>> NamesAsync(this IQueryable<TenantEntity> companies, CancellationToken cancellationToken) =>
        companies.AsNoTracking().Select(company => new { company.Id, company.Name })
            .ToDictionaryAsync(company => company.Id, company => company.Name, cancellationToken);
}
