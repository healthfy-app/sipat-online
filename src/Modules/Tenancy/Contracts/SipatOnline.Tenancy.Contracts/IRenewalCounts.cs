using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Contracts;

/// <summary>
/// How many times each company was opened again: the renewals bought on the site that were not undone, and the times the
/// operation opened a closed one. They are the ones the company's own page lists, one by one.
/// </summary>
public interface IRenewalCounts
{
    /// <summary>In one question, the count of each company that has any, or only of the one asked.</summary>
    Task<IReadOnlyDictionary<Guid, int>> ByCompanyAsync(TenantId? only, CancellationToken cancellationToken);
}
