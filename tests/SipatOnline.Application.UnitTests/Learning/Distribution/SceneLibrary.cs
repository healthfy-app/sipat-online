using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>The library that has the games of <see cref="DayScene"/>.</summary>
internal static class SceneLibrary
{
    public static FakeGames Games()
    {
        var games = new FakeGames([]);
        foreach (var id in new[] { DayScene.Quiz, DayScene.Puzzle })
            games.Kept[id] = new GameModule(id, "Capacetes", GamificationGameType.Quiz, [new GameQuestion("Qual capacete?", ["Azul", "Amarelo"], 1)], DayScene.Now);
        return games;
    }

    /// <summary>A course ready to be delivered, with its games as this library has them.</summary>
    public static PreparedDay Prepared(PlatformCourse course) =>
        new(course, new CourseSnapshots(Games()).CreateSnapshotAsync(course, default).Result.Value);
}
