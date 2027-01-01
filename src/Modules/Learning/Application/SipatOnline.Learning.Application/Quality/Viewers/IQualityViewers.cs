using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <summary>Who is behind the numbers of the video quality.</summary>
public interface IQualityViewers
{
    /// <summary>Whoever has a session in the cut, once each, with what their sessions in it add up to.</summary>
    Task<Page<QualityViewer>> InAsync(QualityFilter filter, SessionCut cut, ListAsked list, CancellationToken cancellationToken);
}
