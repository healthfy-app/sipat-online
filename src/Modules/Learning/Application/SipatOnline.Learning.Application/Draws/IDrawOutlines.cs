using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Learning.Application.Draws;

/// <summary>The draws of a company as the lists need them: how many are in each urn and who was drawn, not the urns themselves.</summary>
public interface IDrawOutlines
{
    /// <summary>The draws of the company, newest first (see <see cref="DrawOutline"/>).</summary>
    Task<IReadOnlyList<DrawOutline>> OfCompanyAsync(Guid tenantId, CancellationToken cancellationToken);

    /// <summary>The entries of one person in the urns of the company, by draw.</summary>
    Task<IReadOnlyDictionary<Guid, DrawEntry>> EntriesOfAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken);
}
