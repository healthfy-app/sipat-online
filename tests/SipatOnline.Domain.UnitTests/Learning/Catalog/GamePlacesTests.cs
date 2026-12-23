using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>A game stays beside its video when the videos of a training change.</summary>
public sealed class GamePlacesTests
{
    private static readonly Guid MondayId = Guid.NewGuid();
    private static readonly Guid TuesdayId = Guid.NewGuid();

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

        var followed = GamePlaces.Follow(games, [First, Second, Third], [New, First, Second]);

        Assert.Equal([games[0], games[1] with { AfterVideoCount = 2 }], followed);
        Assert.Same(games, GamePlaces.Follow(games, [First, Second, Third], [First, Second, Third]));
    }

    [Fact]
    public void A_count_past_the_end_is_the_last_video()
    {
        Assert.Equal(2, GamePlaces.Move([First, Second], [First, Second, New], 9));
    }
}
