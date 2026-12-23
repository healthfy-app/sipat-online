using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Learning.Domain.Programs;

/// <summary>
/// The days of a training, which are its Títulos: a day has the id of its Título, its name, date and assunto, the videos
/// in it, in order, and the games that open among them.
/// </summary>
public static class GridDays
{
    public static IReadOnlyList<ProgramDay> Days(this TrainingGrid grid)
    {
        var games = grid.InOrder();
        return [.. DaySpan.Of(grid).Select(span =>
        {
            var held = games.Where(span.Holds).ToArray();
            return new ProgramDay(span.Lesson.Id, span.Lesson.Title, span.Lesson.Date, span.Lesson.Subject, span.VideoIds,
                [.. held.Select(game => game.ModuleId).Distinct()],
                [.. held.Select(game => new ProgramGamePlace(game.ModuleId, span.PlaceOf(game)))]);
        })];
    }

    /// <summary>
    /// The training with these days: one that was there keeps its Título, a new one gets its own, one taken out goes away.
    /// The videos follow in order, each with the name it has in this training. A game goes where the board put it; one it
    /// gives no place stays as far from the day's first video as it was, and a new one comes after the day's last video.
    /// </summary>
    public static TrainingGrid WithDays(this TrainingGrid grid, IReadOnlyList<ProgramDay> days)
    {
        var before = grid.Days().ToDictionary(day => day.Id);
        var texts = grid.Lessons.ToDictionary(lesson => lesson.Id, lesson => lesson.Description);
        var names = grid.Videos.ToDictionary(video => video.VideoId, video => video.Title);
        var games = new List<GridGame>();
        var start = 0;
        foreach (var (index, day) in days.Index())
        {
            var count = day.VideoIds.Count;
            ProgramGamePlace[] places = [.. day.GamePlaces ?? [], .. before.GetValueOrDefault(day.Id)?.GamePlaces ?? []];
            games.AddRange(day.GameIds.Distinct().Select((id, order) =>
            {
                var place = Math.Clamp(places.FirstOrDefault(item => item.GameId == id)?.AfterVideo ?? count, 0, count);
                // before the first video of a day that is not the first: the count alone says the end of the day before
                return new GridGame(id, start + place, order, place == 0 && index > 0 ? day.Id : null);
            }));
            start += count;
        }

        return new TrainingGrid(
            [.. days.Select(day => new GridLesson(day.Id, day.Title, texts.GetValueOrDefault(day.Id), day.Date, day.Subject))],
            [.. days.SelectMany(day => day.VideoIds.Select(id => new PlacedVideo(id, day.Id, names.GetValueOrDefault(id))))],
            games);
    }

    /// <summary>
    /// Where each game of a day opens in it: before its videos when it opens the day, or after the video of the day the
    /// training has it after. One with no such place here (a program has no training behind it) comes after the last video.
    /// </summary>
    /// <param name="first">The first day: it opens with the games the training has before every video.</param>
    public static IReadOnlyList<CourseModulePlacement> PlacesOf(this TrainingGrid grid, ProgramDay day, bool first)
    {
        var (games, videoIds) = (grid.InOrder(), day.VideoIds.ToList());
        return [.. (day.GameIds ?? []).Select(id => new CourseModulePlacement(
            id, games.Where(game => game.ModuleId == id).Select(PlaceOf).FirstOrDefault(place => place is not null) ?? videoIds.Count))];

        int? PlaceOf(GridGame game)
        {
            if (game.OpensLessonId is { } opened) return opened == day.Id ? 0 : null;
            if (game.AfterVideoCount < 1) return first ? 0 : null;
            if (game.AfterVideoCount > grid.Videos.Count) return null;
            var at = videoIds.IndexOf(grid.Videos[game.AfterVideoCount - 1].VideoId);
            return at < 0 ? null : at + 1;
        }
    }

    private static GridGame[] InOrder(this TrainingGrid grid) => [.. grid.Games.OrderBy(game => game.AfterVideoCount).ThenBy(game => game.Order)];
}
