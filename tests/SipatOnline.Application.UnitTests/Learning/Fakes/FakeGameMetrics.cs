using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.GameMetrics;

namespace SipatOnline.Application.UnitTests.Learning.Fakes;

/// <summary>What was made in each game of the one company there is, and in the library.</summary>
internal sealed class FakeGameMetrics : IGameMetricsReads
{
    public List<PlayedGame> Played { get; } = [];

    public List<LibraryGameMetric> Library { get; } = [];

    public Task<IReadOnlyList<PlayedGame>> OfCompanyAsync(Guid companyId, PeopleScope scope, Guid? sectorId, CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<PlayedGame>>(Played);

    public Task<IReadOnlyList<LibraryGameMetric>> OfLibraryAsync(CancellationToken cancellationToken) =>
        Task.FromResult<IReadOnlyList<LibraryGameMetric>>(Library);
}
