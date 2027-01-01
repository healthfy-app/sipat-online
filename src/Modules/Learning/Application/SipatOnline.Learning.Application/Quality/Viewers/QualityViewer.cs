using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Quality;

namespace SipatOnline.Learning.Application.Quality.Viewers;

/// <summary>Somebody behind a number of the video quality, and how the videos went for them. Without a name, the account is gone.</summary>
public sealed record QualityViewer(
    Guid PersonId, string? Person, string? Login, string? Unit, int Sessions, int Stalled, int NeverStarted, double StalledTimePercent)
{
    public static ColumnOrder<QualityViewerColumn> MostTrouble { get; } = new(QualityViewerColumn.Stalled, true);
}
