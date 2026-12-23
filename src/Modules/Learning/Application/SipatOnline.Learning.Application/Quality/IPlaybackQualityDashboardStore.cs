namespace SipatOnline.Learning.Application.Quality;

public interface IPlaybackQualityDashboardStore
{
    Task<CompanyQualityScope?> FindScopeAsync(Guid companyId, CancellationToken cancellationToken);

    Task<QualityAggregate> AggregateAsync(Guid companyId, Guid sipatId, int? day, CancellationToken cancellationToken);

    Task<IReadOnlyList<CompanyQualityTotals>> CompareAsync(
        DateTimeOffset from, DateTimeOffset toExclusive, CancellationToken cancellationToken);
}
