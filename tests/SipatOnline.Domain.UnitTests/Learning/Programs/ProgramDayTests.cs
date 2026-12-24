using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Programs;

public sealed class ProgramDayTests
{
    private readonly PlatformCourseVideo ready = Video("Extintores");
    private readonly PlatformCourseVideo processing = Video("Altura") with { Status = PlatformVideoStatus.Processing };

    [Fact]
    public void A_day_is_kept_with_an_id_of_its_own_no_loose_spaces_and_only_the_places_of_its_games()
    {
        var (game, other) = (Guid.NewGuid(), Guid.NewGuid());
        var day = new ProgramDay(Guid.Empty, "  Fogo ", null, "  ", [], [game], [new(game, 1), new(other, 0)]).Tidied();

        Assert.NotEqual(Guid.Empty, day.Id);
        Assert.Equal(("Fogo", (string?)null), (day.Title, day.Subject));
        Assert.Equal([new ProgramGamePlace(game, 1)], day.GamePlaces);
        Assert.Equal(day.Id, day.Tidied().Id);
    }

    [Fact]
    public void What_does_not_fit_in_a_day_is_refused()
    {
        var day = new ProgramDay(Guid.NewGuid(), "Fogo", null, null, [ready.Id], []);
        Guid[] tooManyGames = [.. Enumerable.Range(0, ProgramLimits.MaximumGamesPerDay + 1).Select(_ => Guid.NewGuid())];
        Guid[] tooManyVideos = [.. Enumerable.Range(0, ProgramLimits.MaximumVideosPerDay + 1).Select(_ => Guid.NewGuid())];

        Assert.Null(Refuse(day));
        Assert.Equal(ProgramDayErrors.TitleInvalid, Refuse(day with { Title = "" }));
        Assert.Equal(ProgramDayErrors.TitleInvalid, Refuse(day with { Title = new string('a', ProgramLimits.MaximumDayTitleLength + 1) }));
        Assert.Equal(ProgramDayErrors.SubjectInvalid("Fogo"), Refuse(day with { Subject = new string('a', ProgramLimits.MaximumSubjectLength + 1) }));
        Assert.Equal(ProgramDayErrors.VideosInvalid("Fogo"), Refuse(day with { VideoIds = tooManyVideos }));
        Assert.Equal(ProgramDayErrors.VideoRepeated("Fogo"), Refuse(day with { VideoIds = [ready.Id, ready.Id] }));
        Assert.Equal(ProgramDayErrors.VideoNotFound("Fogo"), Refuse(day with { VideoIds = [Guid.NewGuid()] }));
        Assert.Equal(ProgramDayErrors.VideoProcessing("Altura"), Refuse(day with { VideoIds = [processing.Id] }));
        Assert.Equal(ProgramDayErrors.GamesInvalid("Fogo"), Refuse(day with { GameIds = tooManyGames }));
        Assert.Equal(ProgramDayErrors.GamesInvalid("Fogo"), Refuse(day with { GameIds = [ready.Id, ready.Id] }));
    }

    [Fact]
    public void A_day_without_videos_is_kept_only_while_it_may_wait_for_them()
    {
        var day = new ProgramDay(Guid.NewGuid(), "Fogo", null, null, [], []);

        Assert.Null(Refuse(day, mayBeEmpty: true));
        Assert.Equal(ProgramDayErrors.VideosInvalid("Fogo"), Refuse(day));
    }

    private DomainError? Refuse(ProgramDay day, bool mayBeEmpty = false) =>
        day.Refuse(new[] { ready, processing }.ToDictionary(video => video.Id), mayBeEmpty);

    private static PlatformCourseVideo Video(string title) =>
        new(Guid.NewGuid(), title, "video/mp4", 1, 60_000, default, []);
}
