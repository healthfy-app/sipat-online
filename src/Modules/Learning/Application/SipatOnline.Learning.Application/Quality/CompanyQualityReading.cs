using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>How the videos of a company played, added up and classified. Only the operation, outside any company, reads it.</summary>
public sealed class CompanyQualityReading(
    ITenantContext tenantContext, ICurrentActor actor, IPlaybackQualityDashboardStore store, WorstPlayback worst)
{
    public async Task<Result<CompanyPlaybackQuality>> OfAsync(Guid companyId, Guid? sipatId, int? day, CancellationToken cancellationToken)
    {
        var found = await CompanyAsync(companyId, sipatId, cancellationToken);
        if (!found.IsSuccess) return found.Error;

        var nothing = NothingPlayed(found.Value, day);
        return Result<CompanyPlaybackQuality>.Success(found.Value.SessionsOf(sipatId, day) is { } sessions
            ? await PlayedAsync(nothing, sessions, cancellationToken)
            : nothing);
    }

    /// <summary>The company, for whoever may read how its videos played, when it has the training that was asked for.</summary>
    public async Task<Result<QualityCompany>> CompanyAsync(Guid companyId, Guid? sipatId, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return PlaybackQualityErrors.Forbidden;
        if (await store.FindCompanyAsync(companyId, cancellationToken) is not { } company) return PlaybackQualityErrors.CompanyNotFound;
        if (sipatId is not null && company.Trainings.All(item => item.Id != sipatId)) return PlaybackQualityErrors.TrainingNotFound;
        return Result<QualityCompany>.Success(company);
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
