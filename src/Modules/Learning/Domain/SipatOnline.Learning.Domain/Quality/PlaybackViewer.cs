namespace SipatOnline.Learning.Domain.Quality;

/// <summary>What the person watched on, and the connection they had: a browser may tell nothing of it.</summary>
public sealed record PlaybackViewer(PlaybackDevice Device, string? ConnectionType, double? DownlinkMbps)
{
    private const double MaximumDownlinkMbps = 10_000;

    private static readonly string[] ConnectionTypes = ["slow-2g", "2g", "3g", "4g"];

    internal bool IsKnown =>
        (ConnectionType is null || ConnectionTypes.Contains(ConnectionType, StringComparer.Ordinal))
        && DownlinkMbps is null or (>= 0 and <= MaximumDownlinkMbps)
        && Enum.IsDefined(Device);
}
