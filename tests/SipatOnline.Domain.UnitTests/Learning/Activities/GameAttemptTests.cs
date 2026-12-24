using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Domain.UnitTests.Learning.Activities;

public sealed class GameAttemptTests
{
    [Fact]
    public void A_quiz_gives_no_more_than_its_right_answers_allow()
    {
        var attempt = GameAttempt.Completed(MadeUpGames.Quiz(2), score: 9_999, stars: 9, [new(0, true, 0), new(1, false, 1)]);

        // one hit: 100 points and the 50 of a quick answer
        Assert.Equal((150, 3), (attempt.Score, attempt.Stars));
    }

    [Theory]
    [InlineData(GamificationGameType.Memory, 1_200)]
    [InlineData(GamificationGameType.RiskSpotting, 600)]
    [InlineData(GamificationGameType.Puzzle, 900)]
    [InlineData(GamificationGameType.Ordering, 300)]
    public void A_game_that_asks_nothing_gives_no_more_than_its_board_allows(GamificationGameType kind, int most) =>
        Assert.Equal(most, GameAttempt.Completed(MadeUpGames.Board(kind), 1_000_000, 0, null).Score);

    [Theory]
    [InlineData(GameDifficulty.Easy, 675)]
    [InlineData(GameDifficulty.Hard, 3_600)]
    public void The_level_of_a_puzzle_changes_its_pieces_and_what_each_one_is_worth(GameDifficulty level, int most) =>
        Assert.Equal(most, GameAttempt.Completed(MadeUpGames.Board(GamificationGameType.Puzzle) with { Difficulty = level }, 1_000_000, 0, null).Score);

    [Fact]
    public void No_game_gives_more_than_the_limit_of_the_platform_nor_less_than_nothing()
    {
        var puzzle = MadeUpGames.Board(GamificationGameType.Puzzle);
        Assert.Equal(GameAttempt.MaximumScore, GameAttempt.Completed(puzzle with { Content = puzzle.Content! with { Columns = 12 } }, 1_000_000, 0, null).Score);
        Assert.Equal((0, 0), (GameAttempt.Completed(MadeUpGames.Memory(), -5, -1, null).Score, GameAttempt.Completed(MadeUpGames.Memory(), -5, -1, null).Stars));
    }

    [Fact]
    public void Only_the_first_answer_to_a_question_the_game_has_is_kept()
    {
        var attempt = GameAttempt.Completed(MadeUpGames.Quiz(2), 0, 0, [new(0, true, 0), new(0, false, 1), new(7, true, 0), new(-1, true, 0), new(1, true, 9)]);

        // an alternative the question does not have is kept as "the page did not say"
        Assert.Equal([new KeptAnswer(0, true, 0), new KeptAnswer(1, true, null)], attempt.Answers);
    }

    [Fact]
    public void An_answer_is_kept_by_the_number_of_its_question_and_not_by_its_place()
    {
        var quiz = MadeUpGames.Quiz(2);
        var moved = quiz with { Questions = [quiz.Questions[1] with { Number = 1 }, quiz.Questions[0] with { Number = 0 }] };
        var attempt = GameAttempt.Completed(moved, 1_000, 3, [new(0, true, 0), new(1, false, 1)]);
        Assert.Equal([new KeptAnswer(1, true, 0), new KeptAnswer(0, false, 1)], attempt.Answers);
        // the points are of the places the page answered by
        Assert.Equal(150, attempt.Score);
    }

    [Fact]
    public void A_skipped_game_has_nothing()
    {
        Assert.Equal((ActivityOutcomes.Skipped, 0, 0), (GameAttempt.Skipped.Outcome, GameAttempt.Skipped.Score, GameAttempt.Skipped.Stars));
        Assert.Empty(GameAttempt.Skipped.Answers);
    }
}
