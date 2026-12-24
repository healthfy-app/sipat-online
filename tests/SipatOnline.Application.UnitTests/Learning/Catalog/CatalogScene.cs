using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Videos;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Games;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;

namespace SipatOnline.Application.UnitTests.Learning.Catalog;

/// <summary>The catalog and whoever asks for it: its trainings, videos and games, and a journal of what happened in which order.</summary>
internal sealed class CatalogScene
{
    private readonly VideoScene around;

    /// <param name="company">The company the request runs in; none for the operation.</param>
    public CatalogScene(Guid? company = null)
    {
        around = new VideoScene(company);
        Courses = new FakeCourses(around.Journal, around.Library, around.Grids);
        Stops = new FakeCheckpoints(around.Journal);
        Games = new FakeGames(around.Journal);
    }

    public List<string> Journal => around.Journal;

    public FakeCurrentActor Actor => around.Actor;

    public FakeTenantContext Tenant => around.Tenant;

    public FixedClock Clock => around.Clock;

    public CatalogAccessGrant Grant => around.Grant;

    public FakeAuditTrail Audit => around.Audit;

    public FakeUnitOfWork UnitOfWork => around.UnitOfWork;

    public CatalogAccess Access => around.Access;

    public AuditedChange Changes => around.Changes;

    public AuditLines Lines => around.Lines;

    public FakeVideoLibrary Library => around.Library;

    public FakeCourses Courses { get; }

    public FakeGrids Grids => around.Grids;

    /// <summary>The games in the middle of the videos.</summary>
    public FakeCheckpoints Stops { get; }

    public FakeGames Games { get; }

    public GamesOfTraining GameRules => new(Games);

    /// <summary>The games in the middle that a video brings from the operation's models.</summary>
    public ModelCheckpoints ModelStops => new(Stops, Games);

    public CourseChanges CourseChanges => new(Access, Courses, Grids, Changes);

    public CourseDetailsChange DetailsChange => new(Courses, Courses, CourseChanges);

    public CourseVideoRules VideoRules => new(Library);

    public ProgramDayRules DayRules => new(Library, Games);

    /// <summary>The person who asks, as whoever made something is kept.</summary>
    public Guid Person => Guid.Parse(Actor.UserId!);

    /// <summary>A video in the library.</summary>
    public PlatformCourseVideo Video(string title = "Ergonomia", PlatformVideoStatus status = PlatformVideoStatus.Ready)
    {
        var video = VideoScene.Video(status) with { Title = title };
        return around.Keep(video);
    }

    /// <summary>A training in the catalog, with these videos.</summary>
    public PlatformCourse Course(PlatformCourseStatus status = PlatformCourseStatus.Draft, Guid? company = null, params PlatformCourseVideo[] videos)
    {
        var course = new PlatformCourse(Guid.NewGuid(), "Altura", null, VideoScene.Now, status, true, videos, [], TenantId: company);
        Grids.Kept[course.Id] = new TrainingGrid([], [.. videos.Select(video => new PlacedVideo(video.Id, null))], []);
        return Courses.Kept[course.Id] = course;
    }

    /// <summary>A game in the library: the operation's, or a company's own.</summary>
    public GameModule Game(string title = "Capacetes", Guid? company = null, Guid? author = null)
    {
        var game = new GameModule(
            Guid.NewGuid(), title, GamificationGameType.Quiz, [Question], VideoScene.Now, TenantId: company, CreatedBy: author);
        return Games.Kept[game.Id] = game;
    }

    public static GameQuestion Question { get; } = new("Qual capacete?", ["Azul", "Amarelo"], 1);

    /// <summary>A quiz as it is written.</summary>
    public static GameDefinition Quiz(string? title = "Capacetes") => new(title, GamificationGameType.Quiz, [Question], null);
}
