using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Programs;

/// <summary>The days of a training are its Títulos: how the grid reads as days, and what the days make of the grid.</summary>
public sealed class GridDaysTests
{
    private static readonly GridLesson Monday = new(Guid.NewGuid(), "Segunda", "Abertura", new DateOnly(2027, 3, 1), "EPI");
    private static readonly GridLesson Tuesday = new(Guid.NewGuid(), "Terça");
    private static readonly PlacedVideo First = new(Guid.NewGuid(), Monday.Id, "Boas-vindas");
    private static readonly PlacedVideo Second = new(Guid.NewGuid(), Monday.Id);
    private static readonly PlacedVideo Third = new(Guid.NewGuid(), Tuesday.Id);
    private static readonly Guid Quiz = Guid.NewGuid();
    private static readonly Guid Puzzle = Guid.NewGuid();

    private static TrainingGrid Week(params GridGame[] games) => new([Monday, Tuesday], [First, Second, Third], games);

    [Fact]
    public void A_day_is_its_titulo_with_its_videos_and_the_games_among_them()
    {
        var days = Week(new(Quiz, 2, 1), new(Puzzle, 1, 0), new(Quiz, 0, 2), new(Puzzle, 3, 0)).Days();

        Assert.Equal((Monday.Id, "Segunda", Monday.Date, "EPI"), (days[0].Id, days[0].Title, days[0].Date, days[0].Subject));
        Assert.Equal([First.VideoId, Second.VideoId], days[0].VideoIds);
        Assert.Equal([new ProgramGamePlace(Quiz, 0), new ProgramGamePlace(Puzzle, 1), new ProgramGamePlace(Quiz, 2)], days[0].GamePlaces);
        // the same game twice in a day is listed once
        Assert.Equal([Quiz, Puzzle], days[0].GameIds);
        Assert.Equal((Tuesday.Id, null, null), (days[1].Id, days[1].Date, days[1].Subject));
        Assert.Equal([new ProgramGamePlace(Puzzle, 1)], days[1].GamePlaces);
        Assert.Empty(TrainingGrid.Empty.Days());
    }

    [Fact]
    public void A_game_past_the_end_is_of_the_last_day_and_an_old_video_with_no_titulo_of_the_first()
    {
        var days = (Week(new GridGame(Quiz, 9, 0)) with { Videos = [First, Second, Third with { LessonId = null }] }).Days();

        Assert.Equal([First.VideoId, Second.VideoId, Third.VideoId], days[0].VideoIds);
        Assert.Equal([new ProgramGamePlace(Quiz, 0)], days[1].GamePlaces);
        Assert.Empty(days[0].GameIds);
    }

    [Fact]
    public void Games_at_the_same_point_keep_their_turn()
    {
        var days = Week(new(Quiz, 1, 1), new(Puzzle, 1, 0)).Days();

        Assert.Equal([Puzzle, Quiz], days[0].GameIds);
    }

    [Fact]
    public void The_same_games_in_the_same_places_are_no_change_however_they_were_numbered()
    {
        // the list of the content numbers the games of the whole training, one after the other; the days, those of each day
        var grid = Week(new(Quiz, 1, 0), new(Puzzle, 1, 1), new(Quiz, 3, 2));

        Assert.False(GridChange.Between(grid, grid.WithDays(grid.Days())).Changed);
        Assert.True(GridChange.Between(grid, Week(new(Quiz, 1, 1), new(Puzzle, 1, 0), new(Quiz, 3, 2))).Changed);
        Assert.True(GridChange.Between(grid, Week(new(Quiz, 1, 0), new(Puzzle, 1, 1), new(Quiz, 2, 2))).Changed);
    }

    [Fact]
    public void Days_written_keep_the_titulo_they_had_and_the_name_of_each_video()
    {
        var added = new ProgramDay(Guid.NewGuid(), "Quarta", null, "Altura", [Second.VideoId], []);

        var grid = Week().WithDays([added, new ProgramDay(Monday.Id, "Segunda-feira", new DateOnly(2027, 4, 1), null, [Third.VideoId, First.VideoId], [])]);

        Assert.Equal([new GridLesson(added.Id, "Quarta", null, null, "Altura"), new GridLesson(Monday.Id, "Segunda-feira", "Abertura", new DateOnly(2027, 4, 1))],
            grid.Lessons);
        Assert.Equal([new PlacedVideo(Second.VideoId, added.Id), Third with { LessonId = Monday.Id }, First], grid.Videos);
    }

    [Fact]
    public void A_game_goes_where_the_board_put_it_inside_its_day()
    {
        ProgramDay Day(params int[] places) =>
            new(Tuesday.Id, "Terça", null, null, [Third.VideoId], [Quiz], [.. places.Select(place => new ProgramGamePlace(Quiz, place))]);
        ProgramDay monday = new(Monday.Id, "Segunda", null, null, [First.VideoId, Second.VideoId], []);
        int After(ProgramDay day) => Assert.Single(Week().WithDays([monday, day]).Games).AfterVideoCount;

        Assert.Equal(3, After(Day(1)));
        Assert.Equal(3, After(Day(9)));
        Assert.Equal(2, After(Day(-1)));
        // nobody said where: after the day's last video
        Assert.Equal(3, After(Day()));
    }

    [Fact]
    public void A_game_before_the_first_video_of_a_day_opens_that_day_and_not_the_end_of_the_day_before()
    {
        ProgramDay monday = new(Monday.Id, "Segunda", null, null, [First.VideoId, Second.VideoId], [Puzzle], [new ProgramGamePlace(Puzzle, 2)]);
        ProgramDay tuesday = new(Tuesday.Id, "Terça", null, null, [Third.VideoId], [Quiz], [new ProgramGamePlace(Quiz, 0)]);

        var week = Week().WithDays([monday, tuesday]);

        Assert.Equal([new GridGame(Puzzle, 2, 0), new GridGame(Quiz, 2, 0, Tuesday.Id)], week.Games);
        Assert.Equal([Puzzle], week.Days()[0].GameIds);
        Assert.Equal([new ProgramGamePlace(Quiz, 0)], week.Days()[1].GamePlaces);
        Assert.Equal(week.Games, week.WithDays(week.Days()).Games);
        // and that is how the day is delivered
        Assert.Equal([new CourseModulePlacement(Quiz, 0)], week.PlacesOf(tuesday, first: false));
        // the day comes first now: its games open the training
        Assert.Equal([new GridGame(Quiz, 0, 0), new GridGame(Puzzle, 3, 0)], week.WithDays([.. week.Days().Reverse()]).Games);
    }

    [Fact]
    public void A_day_with_no_videos_yet_keeps_its_games()
    {
        ProgramDay monday = new(Monday.Id, "Segunda", null, null, [First.VideoId], []);
        ProgramDay tuesday = new(Tuesday.Id, "Terça", null, null, [], [Quiz]);
        ProgramDay wednesday = new(Guid.NewGuid(), "Quarta", null, null, [Third.VideoId], [Puzzle], [new ProgramGamePlace(Puzzle, 0)]);

        var days = Week().WithDays([monday, tuesday, wednesday]).Days();

        Assert.Equal([[], [Quiz], [Puzzle]], days.Select(day => day.GameIds));
    }

    [Fact]
    public void One_the_board_gives_no_place_stays_as_far_from_the_first_video_as_it_was()
    {
        var before = Week(new GridGame(Quiz, 1, 0), new GridGame(Puzzle, 2, 1));
        ProgramDay Monday_(params Guid[] videos) => new(Monday.Id, "Segunda", null, null, videos, [Puzzle, Quiz]);

        var longer = before.WithDays([Monday_(Third.VideoId, First.VideoId, Second.VideoId)]);
        var shorter = before.WithDays([Monday_(Third.VideoId)]);
        var moved = before.WithDays([Monday_(First.VideoId, Second.VideoId) with { GamePlaces = [new ProgramGamePlace(Quiz, 2)] }]);
        var another = before.WithDays([Monday_(First.VideoId, Second.VideoId) with { Id = Tuesday.Id }]);

        Assert.Equal([new GridGame(Puzzle, 2, 0), new GridGame(Quiz, 1, 1)], longer.Games);
        Assert.Equal([1, 1], shorter.Games.Select(game => game.AfterVideoCount));
        Assert.Equal([2, 2], moved.Games.Select(game => game.AfterVideoCount));
        // in a day it was not in, it comes last
        Assert.Equal([2, 2], another.Games.Select(game => game.AfterVideoCount));
    }

    [Fact]
    public void The_turn_of_the_games_starts_again_in_each_day_and_a_game_repeated_in_one_is_there_once()
    {
        ProgramDay monday = new(Monday.Id, "Segunda", null, null, [First.VideoId], [Quiz, Puzzle, Quiz]);

        var games = Week().WithDays([monday, new ProgramDay(Tuesday.Id, "Terça", null, null, [Third.VideoId], [Puzzle])]).Games;

        Assert.Equal([new GridGame(Quiz, 1, 0), new GridGame(Puzzle, 1, 1), new GridGame(Puzzle, 2, 0)], games);
    }

    [Fact]
    public void What_the_board_reads_and_writes_back_stays_the_same()
    {
        var week = Week(new(Quiz, 0, 0), new(Puzzle, 1, 1), new(Quiz, 3, 0));

        var again = week.WithDays(week.Days());

        Assert.Equal(week.Lessons, again.Lessons);
        Assert.Equal(week.Videos, again.Videos);
        Assert.Equal(week.Games, again.Games);
    }

    [Fact]
    public void A_day_is_delivered_with_each_game_after_the_video_the_training_has_it_after()
    {
        var grid = Week(new(Quiz, 2, 0), new(Puzzle, 0, 0));
        ProgramDay day = new(Monday.Id, "Segunda", null, null, [Second.VideoId, First.VideoId], [Puzzle, Quiz]);

        Assert.Equal([new CourseModulePlacement(Puzzle, 0), new CourseModulePlacement(Quiz, 1)], grid.PlacesOf(day, first: true));
        // only the first day opens with a game that comes before every video: elsewhere, after the last
        Assert.Equal([new CourseModulePlacement(Puzzle, 2), new CourseModulePlacement(Quiz, 1)], grid.PlacesOf(day, first: false));
        // past the last video, as an old training may have it
        Assert.Equal([new CourseModulePlacement(Quiz, 2)], Week(new GridGame(Quiz, 9, 0)).PlacesOf(day with { GameIds = [Quiz] }, first: true));
        // after a video of another day, or in no training at all
        Assert.Equal([new CourseModulePlacement(Quiz, 1)], grid.PlacesOf(day with { VideoIds = [Third.VideoId], GameIds = [Quiz] }, first: true));
        Assert.Equal([new CourseModulePlacement(Quiz, 2)], TrainingGrid.Empty.PlacesOf(day with { GameIds = [Quiz] }, first: true));
    }

    [Fact]
    public void Of_a_game_twice_in_the_training_the_day_takes_the_place_that_is_in_it()
    {
        var grid = Week(new(Quiz, 1, 0), new(Quiz, 3, 1));

        Assert.Equal([new CourseModulePlacement(Quiz, 1)], grid.PlacesOf(new(Tuesday.Id, "Terça", null, null, [Third.VideoId, Second.VideoId], [Quiz]), first: false));
    }
}
