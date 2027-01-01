using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Application.UnitTests.Quality;

/// <summary>No video stalled and nobody had trouble.</summary>
internal sealed class NobodyHadTrouble : IWorstPlaybackStore
{
    public Task<IReadOnlyList<QualityGroup>> VideosAsync(QualityFilter filter, int minimumSessions, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QualityGroup>>([]);

    public Task<IReadOnlyList<QualityGroup>> PeopleAsync(QualityFilter filter, double stalledShare, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<QualityGroup>>([]);

    public Task<IReadOnlyDictionary<Guid, PlayedTitle>> TitlesAsync(IReadOnlyCollection<Guid> videoIds, CancellationToken cancellationToken) =>
        throw new InvalidOperationException();

    public Task<IReadOnlyDictionary<Guid, ViewerName>> NamesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        throw new InvalidOperationException();
}
