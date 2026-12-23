using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>The sessions of a training by video and by person, and the names of the few that are shown.</summary>
public interface IWorstPlaybackStore
{
    /// <summary>The videos played at least <paramref name="minimumSessions"/> times.</summary>
    Task<IReadOnlyList<QualityGroup>> VideosAsync(QualityFilter filter, int minimumSessions, CancellationToken cancellationToken);

    /// <summary>The people a video never started for, or whose videos were stalled for more than <paramref name="stalledShare"/> of the time.</summary>
    Task<IReadOnlyList<QualityGroup>> PeopleAsync(QualityFilter filter, double stalledShare, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, PlayedTitle>> TitlesAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, ViewerName>> NamesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);
}
