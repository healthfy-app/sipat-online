using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>How the videos of a company played, added up and classified. Only the operation, outside any company, reads it.</summary>
public sealed class CompanyQualityReading(
    ITenantContext tenantContext, ICurrentActor actor, IPlaybackQualityDashboardStore store, WorstPlayback worst)
{
    public async Task<Result<CompanyPlaybackQuality>> OfAsync(Guid companyId, Guid? sipatId, int? day, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PlaybackQualityErrors.Forbidden;
        if (await store.FindCompanyAsync(companyId, cancellationToken) is not { } company) return PlaybackQualityErrors.CompanyNotFound;
        if (sipatId is not null && company.Trainings.All(item => item.Id != sipatId)) return PlaybackQualityErrors.TrainingNotFound;

        var nothing = NothingPlayed(company, day);
        return Result<CompanyPlaybackQuality>.Success((sipatId ?? company.Shown?.Id) is { } training
            ? await PlayedAsync(nothing, new QualityFilter(companyId, training, day), cancellationToken)
            : nothing);
    }

    private static CompanyPlaybackQuality NothingPlayed(QualityCompany company, int? day) => new(
        company.Id,
        company.Name,
        company.Key,
        company.Trainings.Select(item => new SipatOption(item.Id, item.Title, item.StartsAt)).ToArray(),
        SipatId: null,
        day,
        Days: [],
        PlaybackQualityThresholds.Evaluate(QualityTotals.None),
        HourBucket.WholeDay([]),
        ByConnection: [],
        ByDevice: [],
        ByQuality: [],
        ByDay: [],
        Videos: [],
        People: [],
        ByDelivery: []);

    private async Task<CompanyPlaybackQuality> PlayedAsync(CompanyPlaybackQuality page, QualityFilter filter, CancellationToken cancellationToken) =>
        page with
        {
            SipatId = filter.TrainingId,
            Days = await store.DaysAsync(filter.CompanyId, filter.TrainingId, cancellationToken),
            Indicators = PlaybackQualityThresholds.Evaluate(await store.TotalsAsync(filter, cancellationToken)),
            ByHour = HourBucket.WholeDay(await store.ByHourAsync(filter, cancellationToken)),
            ByConnection = await SplitAsync(QualityDimension.Connection, filter, cancellationToken),
            ByDevice = await SplitAsync(QualityDimension.Device, filter, cancellationToken),
            ByQuality = await SplitAsync(QualityDimension.Quality, filter, cancellationToken),
            ByDay = await SplitAsync(QualityDimension.Day, filter, cancellationToken),
            ByDelivery = await SplitAsync(QualityDimension.Delivery, filter, cancellationToken),
            Videos = await worst.VideosAsync(filter, cancellationToken),
            People = await worst.PeopleAsync(filter, cancellationToken)
        };

    private async Task<IReadOnlyList<QualityBreakdownItem>> SplitAsync(
        QualityDimension dimension, QualityFilter filter, CancellationToken cancellationToken) =>
        (await store.ByAsync(dimension, filter, cancellationToken))
            .Select(item => new QualityBreakdownItem(item.Key, PlaybackQualityThresholds.Evaluate(item.Totals)))
            .ToArray();
}
