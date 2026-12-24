using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Distribution;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

public sealed class ActivityListTests
{
    private static readonly GameModule Quiz = MadeUpGames.Quiz(1);
    private static readonly GameModule Memory = MadeUpGames.Memory() with { CountsForRanking = true };
    private static readonly Dictionary<string, string> NothingYet = [];

    [Fact]
    public void The_games_between_the_videos_come_first_then_the_ones_in_the_middle_of_each()
    {
        var content = new LearningContentSnapshot(true, [Quiz, Memory], [new(Quiz.Id, 1)],
            [new(Guid.NewGuid(), []), new(Guid.NewGuid(), [new(5_000, Memory.Id)])]);
        var lessons = new[] { Video(1), Video(2) };

        var games = ActivityList.Of(content, lessons, new HashSet<Guid>(), new Dictionary<string, string> { ["checkpoint-1-0"] = "completed" });

        Assert.Collection(games,
            game => Assert.Equal(("placement-0", 1, null, null), (game.Id, game.AfterVideoCount, game.LessonId, game.Outcome)),
            game => Assert.Equal(("checkpoint-1-0", 1, lessons[1].Id, "completed"), (game.Id, game.AfterVideoCount, game.LessonId!.Value, game.Outcome)));
        Assert.Equal(5_000, games[1].TimeMilliseconds);
    }

    [Fact]
    public void A_game_counts_for_the_ranking_by_its_mark_of_now()
    {
        var content = new LearningContentSnapshot(true, [Quiz, Memory], [new(Quiz.Id, 0), new(Memory.Id, 0)], []);

        var games = ActivityList.Of(content, [], new HashSet<Guid> { Quiz.Id }, NothingYet);

        Assert.Equal([true, false], games.Select(game => game.Module.CountsForRanking));
    }

    [Fact]
    public void A_game_placed_after_an_extra_opens_after_the_last_video_that_counts()
    {
        var content = new LearningContentSnapshot(true, [Quiz], [new(Quiz.Id, 2), new(Quiz.Id, 3)], []);

        var games = ActivityList.Of(content, [Video(1), Video(2, extra: true), Video(3)], new HashSet<Guid>(), NothingYet);

        Assert.Equal([1, 3], games.Select(game => game.AfterVideoCount));
    }

    [Fact]
    public void A_game_before_every_video_that_counts_opens_at_once()
    {
        var content = new LearningContentSnapshot(true, [Quiz], [new(Quiz.Id, 1)], []);

        Assert.Equal(0, ActivityList.Of(content, [Video(1, extra: true), Video(2)], new HashSet<Guid>(), NothingYet).Single().AfterVideoCount);
    }

    private static LearningLessonProgress Video(int position, bool extra = false) =>
        new(Guid.NewGuid(), $"Vídeo {position}", null, position, 60_000, 0, 0, false, null, IsBonus: extra);
}
