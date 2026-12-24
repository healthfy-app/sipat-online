using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>A game stays beside its video when the videos of a training change, and leaves only with its Título.</summary>
public sealed class GamePlacesTests
{
    private static readonly Guid MondayId = Guid.NewGuid();
    private static readonly Guid TuesdayId = Guid.NewGuid();
    private static readonly GridLesson Monday = new(MondayId, "Segunda");
    private static readonly GridLesson Tuesday = new(TuesdayId, "Terça");

    private static readonly PlacedVideo First = new(Guid.NewGuid(), MondayId);
    private static readonly PlacedVideo Second = new(Guid.NewGuid(), MondayId);
    private static readonly PlacedVideo Third = new(Guid.NewGuid(), TuesdayId);
    private static readonly PlacedVideo New = new(Guid.NewGuid(), MondayId);

    [Fact]
    public void Games_follow_only_when_the_videos_or_their_order_changed()
    {
        Assert.False(GamePlaces.HaveToMove([First, Second], [First, Second]));
        Assert.True(GamePlaces.HaveToMove([First, Second], [Second, First]));
        Assert.True(GamePlaces.HaveToMove([First, Second], [First]));
        // a training that had no video had no place for a game to keep
        Assert.False(GamePlaces.HaveToMove([], [First]));
        // the same videos in another Título: nobody has to move
        Assert.False(GamePlaces.HaveToMove([First], [First with { LessonId = TuesdayId }]));
    }

    [Fact]
    public void A_video_put_in_before_it_pushes_the_game_along()
    {
        Assert.Equal(3, GamePlaces.Move([First, Second, Third], [New, First, Second, Third], 2));
        Assert.Equal(1, GamePlaces.Move([First, Second, Third], [Second, First, Third], 2));
    }

    [Fact]
    public void Without_its_video_it_stays_in_its_titulo_after_the_nearest_one_before_it()
    {
        // after the one before it
        Assert.Equal(1, GamePlaces.Move([First, Second, Third], [First, Third], 2));
        // with none before, after the one that came next
        Assert.Equal(1, GamePlaces.Move([First, Second, Third], [Second, Third], 1));
        // with none of the old ones left there, after the last of the new ones
        Assert.Equal(1, GamePlaces.Move([First, Second, Third], [New, Third], 2));
    }

    [Fact]
    public void In_a_titulo_left_without_videos_the_games_open_it()
    {
        GridGame[] games = [new(Guid.NewGuid(), 0, 0), new(Guid.NewGuid(), 1, 1), new(Guid.NewGuid(), 3, 2)];

        Assert.Equal(0, GamePlaces.Move([First, Second, Third], [First, Second], 3));
        Assert.Equal([games[0], games[1] with { AfterVideoCount = 2 }, games[2] with { OpensLessonId = TuesdayId }],
            Follow(games, [Monday, Tuesday], New, First, Second));
        Assert.Equal([games[0], games[1] with { AfterVideoCount = 0 }, games[2] with { AfterVideoCount = 1 }], Follow(games, [Monday, Tuesday], Third));
        Assert.Equal(games, Follow(games, [Monday, Tuesday], First, Second, Third));
    }

    [Fact]
    public void An_old_training_with_no_titulo_keeps_them_from_its_start()
    {
        GridGame game = new(Guid.NewGuid(), 1, 0);
        var old = new TrainingGrid([], [First with { LessonId = null }], [game]);

        Assert.Equal([game with { AfterVideoCount = 0 }], GamePlaces.Follow(old, [], []));
        Assert.Equal([game], GamePlaces.Follow(old, [Monday], [First]));
    }

    [Fact]
    public void One_that_opens_a_titulo_goes_wherever_the_titulo_goes()
    {
        GridGame opening = new(Guid.NewGuid(), 2, 0, TuesdayId);

        Assert.Equal([opening with { AfterVideoCount = 3 }], Follow([opening], [Monday, Tuesday], New, First, Second, Third));
        // the Título is the first one now: its game opens the training
        Assert.Equal([opening with { AfterVideoCount = 0, OpensLessonId = null }], Follow([opening], [Tuesday, Monday], Third, First, Second));
        // the same videos in the same order, one of them in the other Título
        Assert.Equal([opening with { AfterVideoCount = 1 }], Follow([opening], [Monday, Tuesday], First, Second with { LessonId = TuesdayId }, Third));
        // its only video went to the end of the one before: the game stays, and the video coming back is opened by it again
        Assert.Equal([opening with { AfterVideoCount = 3 }], Follow([opening], [Monday, Tuesday], First, Second, Third with { LessonId = MondayId }));
    }

    [Fact]
    public void And_leaves_only_with_the_titulo()
    {
        GridGame opening = new(Guid.NewGuid(), 2, 0, TuesdayId);

        Assert.Empty(Follow([opening], [Monday], First, Second));
        Assert.Empty(Follow([new GridGame(Guid.NewGuid(), 0, 0)], [Tuesday], Third));
        Assert.Equal([opening], Follow([opening], [Monday, Tuesday], First, Second));
        // with no videos yet, it opens the first one that comes in
        var empty = new TrainingGrid([Monday, Tuesday], [First, Second], [opening]);
        Assert.Equal([opening], GamePlaces.Follow(empty, [Monday, Tuesday], [First, Second, Third]));
    }

    [Fact]
    public void The_titulos_in_any_order_have_the_games_the_board_of_days_would_give_them()
    {
        // a game in each kind of place: opening, between, closing, and in a Título with no videos
        GridLesson empty = new(Guid.NewGuid(), "Quarta");
        var places = new CourseModulePlacement[] { new(Guid.NewGuid(), 0), new(Guid.NewGuid(), 1), new(Guid.NewGuid(), 2), new(Guid.NewGuid(), 2, TuesdayId), new(Guid.NewGuid(), 3), new(Guid.NewGuid(), 3, empty.Id) };
        var grid = new TrainingGrid([Monday, Tuesday, empty], [First, Second, Third], []).WithGames(places);
        GridLesson[][] orders = [[Monday, Tuesday, empty], [Monday, empty, Tuesday], [Tuesday, Monday, empty], [Tuesday, empty, Monday], [empty, Monday, Tuesday], [empty, Tuesday, Monday]];

        foreach (var order in orders)
        {
            var edited = grid.Holding(order, [.. order.SelectMany(lesson => grid.Videos.Where(video => video.LessonId == lesson.Id))]);
            var board = grid.WithDays([.. order.Select(lesson => grid.Days().Single(day => day.Id == lesson.Id))]);

            Assert.Equal(Shape(board), Shape(edited));
            // and back to where they were
            Assert.Equal(Shape(grid), Shape(edited.Holding(grid.Lessons, grid.Videos)));
        }

        static string[] Shape(TrainingGrid grid) => [.. grid.Days().Select(day => $"{day.Title}: {string.Join(", ", day.GamePlaces!)}")];
    }

    private static IReadOnlyList<GridGame> Follow(GridGame[] games, GridLesson[] lessons, params PlacedVideo[] after) =>
        GamePlaces.Follow(new TrainingGrid([Monday, Tuesday], [First, Second, Third], games), lessons, after);

    [Fact]
    public void A_count_past_the_end_is_the_last_video()
    {
        Assert.Equal(2, GamePlaces.Move([First, Second], [First, Second, New], 9));
    }
}
