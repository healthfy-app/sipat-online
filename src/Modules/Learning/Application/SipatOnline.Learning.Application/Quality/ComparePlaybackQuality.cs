using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The video quality of every company side by side, for the operation.</summary>
public sealed class ComparePlaybackQuality(ITenantContext tenantContext, ICurrentActor actor, IPlaybackQualityDashboardStore store, TimeProvider clock)
    : IUseCase<PlaybackQualityComparisonQuery, CompanyQualityComparison>
{
    private const int DefaultPeriodDays = 90;
    private const int MaximumPeriodDays = 366;

    public async Task<Result<CompanyQualityComparison>> HandleAsync(PlaybackQualityComparisonQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PlaybackQualityErrors.Forbidden;

        var end = query.To ?? DateOnly.FromDateTime(clock.GetUtcNow().UtcDateTime);
        var start = query.From ?? end.AddDays(-(DefaultPeriodDays - 1));
        if (start > end || end.DayNumber - start.DayNumber + 1 > MaximumPeriodDays) return PlaybackQualityErrors.PeriodInvalid;

        var companies = await store.CompareAsync(AtMidnightUtc(start), AtMidnightUtc(end.AddDays(1)), cancellationToken);
        return Result<CompanyQualityComparison>.Success(new CompanyQualityComparison(
            start,
            end,
            companies
                .Select(item => new CompanyQualityItem(item.CompanyId, item.Name, PlaybackQualityThresholds.Evaluate(item.Totals)))
                .ToArray()));
    }

    private static DateTimeOffset AtMidnightUtc(DateOnly date) => new(date.ToDateTime(TimeOnly.MinValue), TimeSpan.Zero);
}
