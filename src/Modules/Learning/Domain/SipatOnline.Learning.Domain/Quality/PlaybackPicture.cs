namespace SipatOnline.Learning.Domain.Quality;

/// <summary>The picture the person had: the size of it, and how many times it changed.</summary>
public sealed record PlaybackPicture(string Quality, int QualitySwitches)
{
    private const int MaximumSwitches = 1000;

    private static readonly string[] Qualities = ["single", "1080p", "720p", "480p"];

    internal bool IsKnown =>
        Quality is not null && Qualities.Contains(Quality, StringComparer.Ordinal)
        && QualitySwitches is >= 0 and <= MaximumSwitches;
}
