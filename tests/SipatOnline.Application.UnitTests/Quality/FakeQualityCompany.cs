using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Application.UnitTests.Quality;

/// <summary>One company, or none, whose videos nobody played yet.</summary>
internal sealed class FakeQualityCompany(QualityCompany? company) : IPlaybackQualityDashboardStore
{
    public QualityFilter? Added { get; private set; }

    public Task<QualityCompany?> FindCompanyAsync(Guid companyId, CancellationToken cancellationToken) => Task.FromResult(company);

    public Task<QualityTotals> TotalsAsync(QualityFilter filter, CancellationToken cancellationToken)
    {
        Added = filter;
        return Task.FromResult(QualityTotals.None);
    }

    public Task<IReadOnlyList<HourBucket>> ByHourAsync(QualityFilter filter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<HourBucket>>([]);

    public Task<IReadOnlyList<QualityBucket>> ByAsync(QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QualityBucket>>([]);

    public Task<IReadOnlyList<int>> DaysAsync(Guid companyId, Guid trainingId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<int>>([]);

    public Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
        DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken) => throw new NotSupportedException();
}
