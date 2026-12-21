using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Distribution;

namespace SipatOnline.Application.UnitTests.Learning;

public sealed class ActivityIdsTests
{
    private static readonly Guid Quiz = Guid.NewGuid();
    private static readonly Guid Puzzle = Guid.NewGuid();

    private static LearningContentSnapshot Day(params Guid[] games) =>
        new(true, [], games.Select(game => new CourseModulePlacement(game, 1)).ToArray(), []);

    [Fact]
    public void An_answer_follows_its_game_to_its_new_place()
    {
        var moves = ActivityIds.ActivityMoves(Day(Quiz, Puzzle), [], Day(Puzzle, Quiz), [], ["placement-0"]);

        Assert.Equal([("placement-0", "placement-1")], moves);
    }

    [Fact]
    public void The_answer_of_a_game_taken_out_is_kept_aside_and_comes_back_with_it()
    {
        var aside = ActivityIds.ActivityMoves(Day(Quiz), [], Day(), [], ["placement-0"]);
        Assert.Equal([("placement-0", $"aside-{Quiz:N}-0")], aside);

        var back = ActivityIds.ActivityMoves(Day(), [], Day(Quiz), [], [$"aside-{Quiz:N}-0"]);
        Assert.Equal([($"aside-{Quiz:N}-0", "placement-0")], back);
    }

    [Fact]
    public void Nothing_moves_when_the_games_stay()
    {
        Assert.Empty(ActivityIds.ActivityMoves(Day(Quiz, Puzzle), [], Day(Quiz, Puzzle), [], ["placement-0", "placement-1"]));
    }

    [Theory]
    [InlineData("checkpoint-2-0", 2)]
    [InlineData("checkpoint-x-0", null)]
    [InlineData("checkpoint-2", null)]
    public void The_lesson_of_a_game_in_the_middle_of_a_video(string activityId, int? lesson) =>
        Assert.Equal(lesson, ActivityIds.CheckpointLessonIndex(activityId));
}
