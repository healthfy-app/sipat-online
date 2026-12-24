using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>A course on its way to a day, and the day a company already has of it.</summary>
internal static class DayScene
{
    public static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    public static readonly Guid Quiz = Guid.NewGuid();
    public static readonly Guid Puzzle = Guid.NewGuid();

    /// <summary>Nobody watched or answered anything.</summary>
    public static DayWork NoWork { get; } = new(new HashSet<Guid>(), [], []);

    /// <summary>One of our own videos, with these games in the middle of it.</summary>
    public static PlatformCourseVideo House(string title, params Guid[] games) => new(
        Guid.NewGuid(), title, "video/mp4", 1, 60_000, Now, [.. games.Select((game, index) => new VideoCheckpoint((index + 1) * 10_000, game))]);

    /// <summary>A video of YouTube: an extra while its length is not known.</summary>
    public static PlatformCourseVideo Extra(string id, long length = 0) => new(
        Guid.NewGuid(), id, "video/youtube", 0, length, Now, [], Provider: VideoProvider.YouTube, ExternalId: id);

    public static PlatformCourse Course(PlatformCourseVideo[] videos, params CourseModulePlacement[] games) =>
        new(Guid.NewGuid(), "Altura", "Trabalho em altura", Now, PlatformCourseStatus.Published, true, videos, games);

    /// <summary>What a course with these videos and games brings to a day.</summary>
    public static DayContent Content(PlatformCourseVideo[] videos, params CourseModulePlacement[] games)
    {
        var course = Course(videos, games);
        var revision = LearningTrackRevision.CreateDraft(Guid.NewGuid(), new TenantId(Guid.NewGuid()), 1, Now).Value;
        return DayContent.In(revision, course, new LearningContentSnapshot(
            true, [], [.. games.Select(game => new SnapshotGame(game.ModuleId, game.AfterVideoCount))], [.. videos.Select(video => new SnapshotVideo(video.Id, video.Checkpoints))]));
    }

    /// <summary>The day the company has, delivered with this content.</summary>
    public static PublishedDay Delivered(DayContent content) => new(
        Guid.NewGuid(), Guid.NewGuid(),
        [.. content.Lessons.Select(draft => new PublishedLesson(
            draft.Lesson.Id, draft.Lesson.ProviderAssetReference, draft.Lesson.IsBonus, draft.Lesson.Position))],
        content.Content, HoldsContent: false);

    public static PublishedDay Delivered(PlatformCourseVideo[] videos, params CourseModulePlacement[] games) => Delivered(Content(videos, games));

    /// <summary>The games of the scene, in the library.</summary>
    public static FakeGames Games()
    {
        var games = new FakeGames([]);
        foreach (var id in new[] { Quiz, Puzzle })
            games.Kept[id] = new GameModule(id, "Capacetes", GamificationGameType.Quiz, [new GameQuestion("Qual capacete?", ["Azul", "Amarelo"], 1)], Now);
        return games;
    }
}
