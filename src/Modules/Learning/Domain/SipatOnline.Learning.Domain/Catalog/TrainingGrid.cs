namespace SipatOnline.Learning.Domain.Catalog;

/// <summary>
/// What a training holds: its Títulos in order, its videos in order, each in its Título, and the games between them.
/// Every change to it is worked out here, so a game stays beside its video whoever made the change.
/// </summary>
public sealed record TrainingGrid(IReadOnlyList<GridLesson> Lessons, IReadOnlyList<PlacedVideo> Videos, IReadOnlyList<GridGame> Games)
{
    /// <summary>The name of the Título a training starts with.</summary>
    public const string FirstLesson = "Aula 1";

    public static TrainingGrid Empty { get; } = new([], [], []);

    /// <summary>With these Títulos and the videos in them.</summary>
    public TrainingGrid Holding(IReadOnlyList<GridLesson> lessons, IReadOnlyList<PlacedVideo> videos) =>
        new(lessons, videos, GamePlaces.Follow(this, lessons, videos));

    /// <summary>With these videos, in this order: each stays in its Título, with its name there, and a new one goes to the last.</summary>
    public TrainingGrid WithVideos(IReadOnlyList<Guid> videoIds)
    {
        if (videoIds.Count == 0) return Holding(Lessons, []);
        var grid = WithLesson();
        var last = grid.Lessons[^1].Id;
        var before = grid.Videos.ToDictionary(video => video.VideoId);
        return grid.Holding(grid.Lessons, [.. videoIds.Select(id => before.TryGetValue(id, out var video)
            ? video with { LessonId = video.LessonId ?? last }
            : new PlacedVideo(id, last))]);
    }

    /// <summary>With one more video, after the others, in the last Título.</summary>
    public TrainingGrid Adding(Guid videoId)
    {
        var grid = WithLesson();
        return grid with { Videos = [.. grid.Videos, new PlacedVideo(videoId, grid.Lessons[^1].Id)] };
    }

    /// <summary>
    /// With these games between the videos, in this order. One that opens a Título that is not there does not come in, and one
    /// past the last video comes right after it: the training may have lost a video since the person saw the list.
    /// </summary>
    public TrainingGrid WithGames(IReadOnlyList<CourseModulePlacement> games) => this with
    {
        Games = [.. games.Select((game, order) => GamePlaces.AtOpening(
            new GridGame(game.ModuleId, Math.Min(game.AfterVideoCount, Videos.Count), order, game.OpensLessonId), Lessons, Videos)).OfType<GridGame>()],
    };

    /// <summary>
    /// The same for another training: Títulos of its own, which have no date yet, and the old videos that were in none of
    /// them in an "Aula 1" before the others.
    /// </summary>
    public TrainingGrid Copied()
    {
        var own = Lessons.ToDictionary(lesson => lesson.Id, lesson => lesson with { Id = Guid.NewGuid(), Date = null });
        var first = new GridLesson(Guid.NewGuid(), FirstLesson);
        PlacedVideo[] videos = [.. Videos.Select(video => video with
        {
            LessonId = (video.LessonId is { } lesson && own.TryGetValue(lesson, out var kept) ? kept : first).Id,
        })];
        GridLesson[] before = videos.Any(video => video.LessonId == first.Id) ? [first] : [];
        GridGame[] games = [.. Games.Select(game => game with { OpensLessonId = game.OpensLessonId is { } opened ? own.GetValueOrDefault(opened)?.Id : null })];
        return new TrainingGrid([.. before, .. Lessons.Select(lesson => own[lesson.Id])], videos, games);
    }

    /// <summary>A training without Títulos gets its first one, which also takes in the old videos that had none.</summary>
    private TrainingGrid WithLesson()
    {
        if (Lessons.Count > 0) return this;
        var first = new GridLesson(Guid.NewGuid(), FirstLesson);
        return this with { Lessons = [first], Videos = [.. Videos.Select(video => video with { LessonId = first.Id })] };
    }
}
