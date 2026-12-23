using SipatOnline.Learning.Application.Activities;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

public sealed class GameAttemptTests
{
    [Fact]
    public void A_quiz_gives_no_more_than_its_right_answers_allow()
    {
        var attempt = GameAttempt.Completed(Games.Quiz(2), score: 9_999, stars: 9, [new(0, true, 0), new(1, false, 1)]);

        // one hit: 100 points and the 50 of a quick answer
        Assert.Equal((150, 3), (attempt.Score, attempt.Stars));
    }

    [Fact]
    public void A_game_with_no_answers_to_check_stops_at_the_limit_of_the_platform()
    {
        Assert.Equal(GameAttempt.MaximumScore, GameAttempt.Completed(Games.Memory(), 1_000_000, 0, null).Score);
        Assert.Equal((0, 0), (GameAttempt.Completed(Games.Memory(), -5, -1, null).Score, GameAttempt.Completed(Games.Memory(), -5, -1, null).Stars));
    }

    [Fact]
    public void Only_the_first_answer_to_a_question_the_game_has_is_kept()
    {
        var attempt = GameAttempt.Completed(Games.Quiz(2), 0, 0, [new(0, true, 0), new(0, false, 1), new(7, true, 0), new(-1, true, 0), new(1, true, 9)]);

        // an alternative the question does not have is kept as "the page did not say"
        Assert.Equal([new GameAnswer(0, true, 0), new GameAnswer(1, true, null)], attempt.Answers);
    }

    [Fact]
    public void A_skipped_game_has_nothing()
    {
        Assert.Equal((ActivityOutcomes.Skipped, 0, 0), (GameAttempt.Skipped.Outcome, GameAttempt.Skipped.Score, GameAttempt.Skipped.Stars));
        Assert.Empty(GameAttempt.Skipped.Answers);
    }
}
