using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

/// <summary>What the database adds up for a group of sessions. Percentages are worked out from these, never stored.</summary>
public sealed record QualityTotals(
    int Sessions,
    int NeverStarted,
    int StalledSessions,
    long StallMilliseconds,
    long WatchedMilliseconds,
    double? AverageStartupMilliseconds)
{
    /// <summary>Nothing was played.</summary>
    public static QualityTotals None { get; } = new(0, 0, 0, 0, 0, null);

    /// <summary>How much of the time in front of the video was spent waiting for it, from 0 to 1.</summary>
    public double StalledShare
    {
        get
        {
            var played = WatchedMilliseconds + StallMilliseconds;
            return played > 0 ? (double)StallMilliseconds / played : 0;
        }
    }
}
