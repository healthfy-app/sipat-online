using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Learning.Application.Quality;

public sealed record HourBucket(int Hour, int Sessions, int StalledSessions)
{
    /// <summary>The 24 hours of the day, the ones nobody watched in at zero.</summary>
    public static IReadOnlyList<HourBucket> WholeDay(IReadOnlyList<HourBucket> watched)
    {
        var byHour = watched.ToDictionary(item => item.Hour);
        return Enumerable.Range(0, 24).Select(hour => byHour.GetValueOrDefault(hour) ?? new HourBucket(hour, 0, 0)).ToArray();
    }
}
