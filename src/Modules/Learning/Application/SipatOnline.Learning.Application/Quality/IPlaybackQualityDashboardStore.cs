using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The sessions the players reported, added up where they are kept: only the groups come back, never the sessions.</summary>
public interface IPlaybackQualityDashboardStore
{
    /// <summary>The company and its trainings, the latest first; null when there is no such company.</summary>
    Task<QualityCompany?> FindCompanyAsync(Guid companyId, CancellationToken cancellationToken);

    Task<QualityTotals> TotalsAsync(QualityFilter filter, CancellationToken cancellationToken);

    /// <summary>Only the hours somebody watched in, each the viewer's own hour.</summary>
    Task<IReadOnlyList<HourBucket>> ByHourAsync(QualityFilter filter, CancellationToken cancellationToken);

    /// <summary>The sessions split by one thing, the biggest group first (the days, in their order).</summary>
    Task<IReadOnlyList<QualityBucket>> ByAsync(QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken);

    /// <summary>The days of the training somebody watched on, in order.</summary>
    Task<IReadOnlyList<int>> DaysAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken);

    /// <summary>Every company with a training between the two moments, by name, with what was played in that time.</summary>
    Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
        DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken);
}
