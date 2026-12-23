using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>How the videos of a company played, added up and classified. Only the operation, outside any company, reads it.</summary>
public sealed class CompanyQualityReading(ITenantContext tenantContext, ICurrentActor actor, IPlaybackQualityDashboardStore store)
{
    public async Task<Result<CompanyPlaybackQuality>> OfAsync(Guid companyId, Guid? sipatId, int? day, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PlaybackQualityErrors.Forbidden;
        if (await store.FindScopeAsync(companyId, cancellationToken) is not { } scope) return PlaybackQualityErrors.CompanyNotFound;
        if (sipatId is not null && scope.Sipats.All(item => item.Id != sipatId)) return PlaybackQualityErrors.TrainingNotFound;

        var chosen = sipatId ?? scope.DefaultSipatId;
        var aggregate = chosen is null
            ? new QualityAggregate(new QualityTotals(0, 0, 0, 0, 0, null), EmptyHours(), [], [], [], [], [], [], [])
            : await store.AggregateAsync(companyId, chosen.Value, day, cancellationToken);

        return Result<CompanyPlaybackQuality>.Success(new CompanyPlaybackQuality(
            scope.CompanyId,
            scope.CompanyName,
            scope.CompanyKey,
            scope.Sipats,
            chosen,
            day,
            aggregate.Days,
            PlaybackQualityThresholds.Evaluate(aggregate.Totals),
            aggregate.ByHour,
            Evaluate(aggregate.ByConnection),
            Evaluate(aggregate.ByDevice),
            Evaluate(aggregate.ByQuality),
            Evaluate(aggregate.ByDay),
            aggregate.Videos
                .Select(item => new VideoQualityItem(item.VideoId, item.Title, PlaybackQualityThresholds.Evaluate(item.Totals)))
                .ToArray(),
            aggregate.People,
            Evaluate(aggregate.ByDelivery ?? [])));
    }

    private static QualityBreakdownItem[] Evaluate(IReadOnlyList<QualityBucket> buckets) =>
        buckets.Select(item => new QualityBreakdownItem(item.Key, PlaybackQualityThresholds.Evaluate(item.Totals))).ToArray();

    private static HourBucket[] EmptyHours() =>
        Enumerable.Range(0, 24).Select(hour => new HourBucket(hour, 0, 0)).ToArray();
}
