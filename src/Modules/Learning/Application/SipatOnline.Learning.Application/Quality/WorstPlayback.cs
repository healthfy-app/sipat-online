using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>
/// Where the delivery failed: the videos that stalled the most and the people who had trouble. Names are read only for
/// the ones shown.
/// </summary>
public sealed class WorstPlayback(IWorstPlaybackStore store)
{
    /// <summary>Played fewer times than this, a video says nothing about itself.</summary>
    public const int MinimumSessionsPerVideo = 3;

    public const int MaximumVideos = 10;

    public const int MaximumPeople = 50;

    /// <summary>Stalled for more than this share of the time, a person had trouble.</summary>
    public const double TroubleStalledShare = 0.10;

    public async Task<IReadOnlyList<VideoQualityItem>> VideosAsync(QualityFilter filter, CancellationToken cancellationToken)
    {
        var worst = (await store.VideosAsync(filter, MinimumSessionsPerVideo, cancellationToken))
            .OrderByDescending(item => item.Totals.StalledShare)
            .ThenByDescending(item => item.Totals.Sessions)
            .Take(MaximumVideos)
            .ToArray();
        if (worst.Length == 0) return [];

        var titles = await store.TitlesAsync(worst.Select(item => item.Key).ToArray(), cancellationToken);
        return worst.Select(item => Video(item, titles.GetValueOrDefault(item.Key))).ToArray();
    }

    public async Task<IReadOnlyList<ProblemParticipant>> PeopleAsync(QualityFilter filter, CancellationToken cancellationToken)
    {
        var worst = (await store.PeopleAsync(filter, TroubleStalledShare, cancellationToken))
            .OrderByDescending(item => item.Totals.NeverStarted)
            .ThenByDescending(item => item.Totals.StalledShare)
            .Take(MaximumPeople)
            .ToArray();
        if (worst.Length == 0) return [];

        var names = await store.NamesAsync(worst.Select(item => item.Key).ToArray(), cancellationToken);
        return worst.Select(item => Person(item, names.GetValueOrDefault(item.Key))).ToArray();
    }

    private static VideoQualityItem Video(QualityGroup video, PlayedTitle? title) => new(
        title is { InLibrary: true } ? video.Key : null,
        title?.Title ?? string.Empty,
        PlaybackQualityThresholds.Evaluate(video.Totals));

    private static ProblemParticipant Person(QualityGroup person, ViewerName? name) => new(
        person.Key,
        name?.DisplayName ?? string.Empty,
        name?.LoginIdentifier ?? string.Empty,
        person.Totals.Sessions,
        person.Totals.NeverStarted,
        person.Totals.StalledShare * 100);
}
