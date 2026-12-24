using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Application.Ranking;

/// <summary>What each company lets its participants see of the ranking.</summary>
public interface IRankingSettingsStore
{
    /// <summary>Read together with the plan, in one go: every page a participant opens asks for them.</summary>
    Task<RankingStanding> GetAsync(Guid companyId, CancellationToken cancellationToken);

    Task SaveAsync(Guid companyId, RankingSettings settings, CancellationToken cancellationToken);
}
