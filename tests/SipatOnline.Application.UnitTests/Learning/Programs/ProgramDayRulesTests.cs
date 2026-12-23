using SipatOnline.Application.UnitTests.Learning.Catalog;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Programs;

/// <summary>What makes the days of a training valid, and in which order what is wrong is said.</summary>
public sealed class ProgramDayRulesTests
{
    private readonly CatalogScene scene = new();

    [Fact]
    public async Task There_are_from_one_to_fourteen_days()
    {
        var day = Day("Dia", scene.Video());

        Assert.Equal(ProgramDayErrors.CountInvalid, (await scene.DayRules.CleanAsync(null, default)).Error);
        Assert.Equal(ProgramDayErrors.CountInvalid, (await Clean()).Error);
        Assert.Equal(ProgramDayErrors.CountInvalid, (await Clean([.. Enumerable.Repeat(day, 15)])).Error);
    }

    [Fact]
    public async Task A_day_is_kept_trimmed_with_its_id_and_a_new_one_gets_an_id()
    {
        var video = scene.Video();
        var (kept, made) = (Day(" Abertura ", video) with { Subject = "  " }, Day("Altura", video) with { Id = Guid.Empty, Subject = " Escadas " });

        var days = (await Clean(kept, made)).Value;

        Assert.Equal((kept.Id, "Abertura", null), (days[0].Id, days[0].Title, days[0].Subject));
        Assert.Equal(("Altura", "Escadas"), (days[1].Title, days[1].Subject));
        Assert.NotEqual(Guid.Empty, days[1].Id);
    }

    [Fact]
    public async Task What_is_wrong_in_a_day_is_said_one_thing_at_a_time()
    {
        var (ready, converting) = (scene.Video(), scene.Video("Resgate", PlatformVideoStatus.Processing));
        var unknown = Guid.NewGuid();
        // everything that can be wrong, and then one thing less each time
        var day = Day(" ") with { Subject = new string('a', 121), VideoIds = [], GameIds = [unknown, unknown] };
        async Task<DomainError> Refused(ProgramDay asked) => (await Clean(asked)).Error;

        Assert.Equal(ProgramDayErrors.TitleInvalid, await Refused(day));
        Assert.Equal(ProgramDayErrors.TitleInvalid, await Refused(day with { Title = new string('a', 161) }));
        Assert.Equal(ProgramDayErrors.SubjectInvalid("Altura"), await Refused(day = day with { Title = "Altura" }));
        Assert.Equal(ProgramDayErrors.VideosInvalid("Altura"), await Refused(day = day with { Subject = null }));
        Assert.Equal(ProgramDayErrors.VideosInvalid("Altura"), await Refused(day with { VideoIds = [.. Enumerable.Range(0, 11).Select(_ => Guid.NewGuid())] }));
        Assert.Equal(ProgramDayErrors.VideoRepeated("Altura"), await Refused(day with { VideoIds = [unknown, unknown] }));
        Assert.Equal(ProgramDayErrors.VideoNotFound("Altura"), await Refused(day with { VideoIds = [unknown, converting.Id] }));
        Assert.Equal(ProgramDayErrors.VideoProcessing("Resgate"), await Refused(day with { VideoIds = [converting.Id, unknown] }));
        Assert.Equal(ProgramDayErrors.GamesInvalid("Altura"), await Refused(day = day with { VideoIds = [ready.Id] }));
        Assert.Equal(ProgramDayErrors.GamesInvalid("Altura"), await Refused(day with { GameIds = [.. Enumerable.Range(0, 6).Select(_ => Guid.NewGuid())] }));
        Assert.Equal(ProgramDayErrors.GameNotFound("Altura"), await Refused(day with { GameIds = [unknown] }));
        Assert.True((await Clean(day with { GameIds = [] })).IsSuccess);
    }

    [Fact]
    public async Task A_game_that_is_gone_is_said_with_the_day_it_was_in()
    {
        var (video, game) = (scene.Video(), scene.Game());

        var days = await Clean(Day("Abertura", video) with { GameIds = [game.Id] }, Day("Altura", video) with { GameIds = [Guid.NewGuid()] });

        Assert.Equal(ProgramDayErrors.GameNotFound("Altura"), days.Error);
    }

    [Fact]
    public async Task The_places_go_along_only_for_the_games_of_the_day()
    {
        var game = scene.Game();
        var place = new ProgramGamePlace(game.Id, 1);

        var days = await Clean(Day("Altura", scene.Video()) with { GameIds = [game.Id], GamePlaces = [place, new ProgramGamePlace(Guid.NewGuid(), 0)] });

        Assert.Equal([place], Assert.Single(days.Value).GamePlaces);
    }

    [Fact]
    public async Task A_day_is_there_once_and_only_a_draft_keeps_one_empty()
    {
        var day = Day("Altura", scene.Video());
        var empty = Day("Abertura");

        Assert.Equal(ProgramDayErrors.Repeated, (await Clean(day, day)).Error);
        Assert.Equal(ProgramDayErrors.VideosInvalid("Abertura"), (await Clean(empty)).Error);
        Assert.True((await scene.DayRules.CleanAsync([empty], default, allowEmptyDays: true)).IsSuccess);
    }

    private static ProgramDay Day(string title, params PlatformCourseVideo[] videos) =>
        new(Guid.NewGuid(), title, null, null, [.. videos.Select(video => video.Id)], []);

    private Task<Result<IReadOnlyList<ProgramDay>>> Clean(params ProgramDay[] days) => scene.DayRules.CleanAsync(days, default);
}
