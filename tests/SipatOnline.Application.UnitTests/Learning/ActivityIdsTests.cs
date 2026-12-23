using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;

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

        // the puzzle too, which nobody answered yet: who answers it while the day changes finds it in its new place
        Assert.Equal([("placement-0", "placement-1"), ("placement-1", "placement-0")], moves);
    }

    [Fact]
    public void Of_a_game_there_twice_the_one_answered_stays_in_the_day()
    {
        var moves = ActivityIds.ActivityMoves(Day(Quiz, Quiz), [], Day(Quiz), [], ["placement-1"]);

        Assert.Equal([("placement-1", "placement-0"), ("placement-0", $"aside-{Quiz:N}-0")], moves);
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

    [Fact]
    public void The_answers_inside_a_video_go_with_it_even_one_of_a_game_it_does_not_list()
    {
        var day = new LearningContentSnapshot(true, [], [], [
            new SnapshotVideo(Guid.NewGuid(), [new VideoCheckpoint(10, Quiz)]), new SnapshotVideo(Guid.NewGuid(), [new VideoCheckpoint(10, Puzzle)])]);

        var moves = ActivityIds.VideoMoves(day, [(0, 2), (1, 1)], ["checkpoint-0-3", "checkpoint-1-0", "placement-0"]);

        Assert.Equal([("checkpoint-0-0", "checkpoint-2-0"), ("checkpoint-0-3", "checkpoint-2-3")], moves);
    }

    [Theory]
    [InlineData("checkpoint-2-0", 2)]
    [InlineData("checkpoint-x-0", null)]
    [InlineData("checkpoint-2", null)]
    public void The_lesson_of_a_game_in_the_middle_of_a_video(string activityId, int? lesson) =>
        Assert.Equal(lesson, ActivityIds.CheckpointLessonIndex(activityId));
}
