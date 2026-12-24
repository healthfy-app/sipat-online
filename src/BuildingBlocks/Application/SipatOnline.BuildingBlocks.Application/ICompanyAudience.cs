using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.BuildingBlocks.Application;

/// <summary>
/// Whose companies the one asking reads on the pages of many companies (likes, comments, chat): the operation every
/// company, a partner's manager (or the operation seeing as that partner) the partner's companies, anyone else none.
/// </summary>
public interface ICompanyAudience
{
    /// <summary>The companies the one asking reads; null when they read none (the page is not theirs).</summary>
    Task<CompanyScope?> ScopeAsync(CancellationToken cancellationToken);
}
