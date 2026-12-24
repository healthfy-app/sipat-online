using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>The days a training of the operation comes to a company with.</summary>
public static class ReadyDays
{
    /// <summary>The Títulos of the training as days, with the videos of each and no games.</summary>
    public static IReadOnlyList<ProgramDay> TitlesOf(PlatformCourse course) =>
        [.. (course.Lessons ?? []).Select(lesson => new ProgramDay(lesson.Id, lesson.Title, null, null, lesson.VideoIds, []))];

    /// <summary>
    /// The videos the company can use, as many to a day as a day takes, and no day without one of ours to watch. A training
    /// never split in Títulos is a single day, with everything in it.
    /// </summary>
    /// <param name="titles">The Títulos of the training, with their games when the company's plan has them.</param>
    /// <param name="blocked">The videos the company's plan does not have.</param>
    public static IReadOnlyList<ProgramDay> Of(PlatformCourse course, IReadOnlyList<ProgramDay> titles, IReadOnlySet<Guid> blocked)
    {
        var usable = course.Videos.Where(video => video.Status == PlatformVideoStatus.Ready && !blocked.Contains(video.Id)).ToDictionary(video => video.Id);
        var split = titles.Any(title => title.VideoIds.Count > 0) ? titles
            : [new ProgramDay(Guid.NewGuid(), course.Title, null, null, [.. course.Videos.Select(video => video.Id)], [])];
        return
        [
            .. split
                .SelectMany(title => title.VideoIds.Where(usable.ContainsKey).Chunk(ProgramLimits.MaximumVideosPerDay)
                    .Select((videos, part) => part == 0 ? title with { VideoIds = videos } : title with { VideoIds = videos, GameIds = [], GamePlaces = [] }))
                .Where(day => day.VideoIds.Any(id => !CatalogVideoKinds.IsBonus(usable[id])))
                // a name nobody typed follows the place the day has now
                .Select((day, index) => day with
                {
                    Id = Guid.NewGuid(),
                    Title = ProgramDayNames.IsUnnamed(day.Title) ? ProgramDayNames.Unnamed(index + 1) : day.Title.UpTo(ProgramLimits.MaximumDayTitleLength),
                })
        ];
    }

    /// <summary>The days in a row, one a day from this date on; weekends are skipped when asked.</summary>
    public static IReadOnlyList<ProgramDay> Dated(IReadOnlyList<ProgramDay> days, DateOnly startsOn, bool weekdaysOnly)
    {
        var date = startsOn;
        var dated = new List<ProgramDay>(days.Count);
        foreach (var day in days)
        {
            while (weekdaysOnly && date.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) date = date.AddDays(1);
            dated.Add(day with { Date = date });
            date = date.AddDays(1);
        }

        return dated;
    }
}
