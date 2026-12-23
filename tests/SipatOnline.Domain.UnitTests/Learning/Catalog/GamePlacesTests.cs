using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>A game stays beside its video when the videos of a training change.</summary>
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
    public void A_titulo_left_without_videos_has_no_place_for_a_game()
    {
        Assert.Equal(0, GamePlaces.Move([First, Second, Third], [First, Second], 3));
    }

    [Fact]
    public void All_of_them_follow_at_once_the_opening_ones_stay_and_the_ones_with_no_place_leave()
    {
        GridGame[] games = [new(Guid.NewGuid(), 0, 0), new(Guid.NewGuid(), 1, 1), new(Guid.NewGuid(), 3, 2)];

        Assert.Equal([games[0], games[1] with { AfterVideoCount = 2 }], Follow(games, [Monday, Tuesday], New, First, Second));
        Assert.Equal(games, Follow(games, [Monday, Tuesday], First, Second, Third));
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
    }

    [Fact]
    public void And_leaves_with_the_titulo_or_with_its_videos()
    {
        GridGame opening = new(Guid.NewGuid(), 2, 0, TuesdayId);

        Assert.Empty(Follow([opening], [Monday], First, Second));
        Assert.Empty(Follow([opening], [Monday, Tuesday], First, Second));
        // a Título that had no videos yet keeps it, and it opens the first one that comes in
        var empty = new TrainingGrid([Monday, Tuesday], [First, Second], [opening]);
        Assert.Equal([opening], GamePlaces.Follow(empty, [Monday, Tuesday], [First, Second, Third]));
    }

    private static IReadOnlyList<GridGame> Follow(GridGame[] games, GridLesson[] lessons, params PlacedVideo[] after) =>
        GamePlaces.Follow(new TrainingGrid([Monday, Tuesday], [First, Second, Third], games), lessons, after);

    [Fact]
    public void A_count_past_the_end_is_the_last_video()
    {
        Assert.Equal(2, GamePlaces.Move([First, Second], [First, Second, New], 9));
    }
}
