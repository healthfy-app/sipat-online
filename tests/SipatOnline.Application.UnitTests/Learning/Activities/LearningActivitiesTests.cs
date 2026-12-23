using SipatOnline.Learning.Application.Activities;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

public sealed class LearningActivitiesTests
{
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly Guid OtherLesson = Guid.NewGuid();

    [Fact]
    public void Without_the_game_the_place_says_which_it_is()
    {
        var first = Games.Between("placement-0", Games.Quiz(1));

        Assert.Same(first, Day(first).Find("placement-0", gameId: null, lessonId: null));
        Assert.Null(Day(first).Find("placement-9", gameId: null, lessonId: null));
    }

    [Fact]
    public void A_game_that_moved_is_found_where_it_is_now()
    {
        var (quiz, memory) = (Games.Quiz(1), Games.Memory());
        // the page showed the quiz at placement-0; the company put the memory game before it meanwhile
        var day = Day(Games.Between("placement-0", memory), Games.Between("placement-1", quiz));

        Assert.Equal("placement-1", day.Find("placement-0", quiz.Id, lessonId: null)?.Id);
        Assert.Null(day.Find("placement-0", Guid.NewGuid(), lessonId: null));
    }

    [Fact]
    public void The_same_game_twice_is_the_one_of_the_video_the_page_showed()
    {
        var quiz = Games.Quiz(1);
        var day = Day(Games.InVideo("checkpoint-0-0", quiz, OtherLesson), Games.InVideo("checkpoint-1-0", quiz, Lesson));

        Assert.Equal("checkpoint-1-0", day.Find("checkpoint-5-0", quiz.Id, Lesson)?.Id);
        Assert.Equal("checkpoint-0-0", day.Find("checkpoint-5-0", quiz.Id, Guid.NewGuid())?.Id);
    }

    private static LearningActivities Day(params LearningActivity[] games) => new(Guid.NewGuid(), games);
}
