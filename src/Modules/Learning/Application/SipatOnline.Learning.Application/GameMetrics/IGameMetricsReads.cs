using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Learning.Application.GameMetrics;

/// <summary>How the games go. What it answers may be a few seconds old.</summary>
public interface IGameMetricsReads
{
    /// <summary>The games played in a company, by the people of these units and of this sector (none: of any). One that was deleted has nothing left to show.</summary>
    Task<IReadOnlyList<PlayedGame>> OfCompanyAsync(Guid companyId, PeopleScope scope, Guid? sectorId, CancellationToken cancellationToken);

    /// <summary>Every game that was played, in all the companies together.</summary>
    Task<IReadOnlyList<LibraryGameMetric>> OfLibraryAsync(CancellationToken cancellationToken);
}
