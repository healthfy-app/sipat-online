using SipatOnline.Learning.Domain.Catalog;

namespace SipatOnline.Domain.UnitTests.Learning.Catalog;

/// <summary>What a training holds after each kind of change, whoever made it.</summary>
public sealed class TrainingGridTests
{
    private static readonly GridLesson Monday = new(Guid.NewGuid(), "Segunda", "Abertura", new DateOnly(2027, 3, 1), "EPI");
    private static readonly GridLesson Tuesday = new(Guid.NewGuid(), "Terça");
    private static readonly PlacedVideo First = new(Guid.NewGuid(), Monday.Id, "Boas-vindas");
    private static readonly PlacedVideo Second = new(Guid.NewGuid(), Monday.Id);
    private static readonly PlacedVideo Third = new(Guid.NewGuid(), Tuesday.Id);
    private static readonly Guid New = Guid.NewGuid();
    private static readonly Guid Quiz = Guid.NewGuid();

    private static readonly TrainingGrid Week = new([Monday, Tuesday], [First, Second, Third], [new GridGame(Quiz, 0, 0), new GridGame(Quiz, 2, 1)]);

    [Fact]
    public void A_game_stays_in_its_titulo_when_its_video_leaves()
    {
        var changed = Week.Holding(Week.Lessons, [new PlacedVideo(New, Tuesday.Id), Third, First]);

        // the game after the second video, which left, stays in its Título: after the first one
        Assert.Equal([(0, 0), (3, 1)], changed.Games.Select(game => (game.AfterVideoCount, game.Order)));
    }

    [Fact]
    public void With_no_video_the_titulos_and_their_games_are_what_is_left()
    {
        var emptied = Week.Holding(Week.Lessons, []);

        Assert.Equal(Week.Lessons, emptied.Lessons);
        Assert.Empty(emptied.Videos);
        Assert.Equal([new GridGame(Quiz, 0, 0), new GridGame(Quiz, 0, 1)], emptied.Games);
    }

    [Fact]
    public void A_training_with_no_titulo_gets_its_first_one_with_the_videos_it_already_had()
    {
        var old = new TrainingGrid([], [First with { LessonId = null }], [new GridGame(Quiz, 1, 0)]);

        var added = old.Adding(New);

        var aula = Assert.Single(added.Lessons);
        Assert.Equal((TrainingGrid.FirstLesson, null, null), (aula.Title, aula.Description, aula.Date));
        Assert.Equal([First with { LessonId = aula.Id }, new PlacedVideo(New, aula.Id)], added.Videos);
        Assert.Equal(old.Games, added.Games);
    }

    [Fact]
    public void An_old_video_with_no_titulo_in_a_training_that_has_them_stays_where_it_is_when_another_comes()
    {
        var old = Week with { Videos = [First, Second with { LessonId = null }] };

        Assert.Equal([First, Second with { LessonId = null }, new PlacedVideo(New, Tuesday.Id)], old.Adding(New).Videos);
    }

    [Fact]
    public void With_other_titulos_the_games_follow_their_videos()
    {
        GridLesson only = new(Guid.NewGuid(), "Dia único");

        var changed = Week.Holding([only], [Third with { LessonId = only.Id }, First with { LessonId = only.Id }, Second with { LessonId = only.Id }]);
        var turned = Week.Holding([Tuesday, Monday], [Third, First, Second]);

        // the one that opened "Segunda" left with it; the other is after its video
        Assert.Equal([3], changed.Games.Select(game => game.AfterVideoCount));
        Assert.Equal([new GridGame(Quiz, 1, 0, Monday.Id), new GridGame(Quiz, 3, 1)], turned.Games);
        Assert.Equal([Tuesday, Monday], turned.Lessons);
    }

    [Fact]
    public void The_games_are_kept_in_the_order_they_were_put()
    {
        var (other, placed) = (Guid.NewGuid(), Week.WithGames([new CourseModulePlacement(Quiz, 2), new CourseModulePlacement(Quiz, 0)]));

        Assert.Equal([new GridGame(Quiz, 2, 0), new GridGame(Quiz, 0, 1)], placed.Games);
        Assert.Equal([new GridGame(other, 1, 0)], placed.WithGames([new CourseModulePlacement(other, 1)]).Games);
        // the training lost videos since the list was seen: after the last one
        Assert.Equal([new GridGame(other, Week.Videos.Count, 0)], placed.WithGames([new CourseModulePlacement(other, 9)]).Games);
        Assert.Equal((Week.Lessons, Week.Videos), (placed.Lessons, placed.Videos));
    }

    [Fact]
    public void A_game_that_opens_a_titulo_is_counted_from_the_start_of_it()
    {
        CourseModulePlacement Opening(Guid lesson) => new(Quiz, 9, lesson);

        Assert.Equal([new GridGame(Quiz, 2, 0, Tuesday.Id)], Week.WithGames([Opening(Tuesday.Id)]).Games);
        // the first one opens with the training
        Assert.Equal([new GridGame(Quiz, 0, 0)], Week.WithGames([Opening(Monday.Id)]).Games);
        Assert.Empty(Week.WithGames([Opening(Guid.NewGuid())]).Games);

        var copy = Week.WithGames([Opening(Tuesday.Id)]).Copied();
        Assert.Equal([new GridGame(Quiz, 2, 0, copy.Lessons[1].Id)], copy.Games);
    }

    [Fact]
    public void A_copy_has_titulos_of_its_own_without_the_dates()
    {
        var copy = Week.Copied();

        // the assunto says what the day is about, so it goes along
        Assert.Equal([("Segunda", "Abertura", null, "EPI"), ("Terça", null, null, null)],
            copy.Lessons.Select(lesson => (lesson.Title, lesson.Description, lesson.Date, lesson.Subject)));
        Assert.Empty(copy.Lessons.Select(lesson => lesson.Id).Intersect([Monday.Id, Tuesday.Id]));
        Assert.Equal([First with { LessonId = copy.Lessons[0].Id }, Second with { LessonId = copy.Lessons[0].Id }, Third with { LessonId = copy.Lessons[1].Id }],
            copy.Videos);
        Assert.Equal(Week.Games, copy.Games);
    }

    [Fact]
    public void In_a_copy_the_old_videos_with_no_titulo_open_it_in_one_of_their_own()
    {
        var copy = (Week with { Videos = [First, Second with { LessonId = null }] }).Copied();

        Assert.Equal([TrainingGrid.FirstLesson, "Segunda", "Terça"], copy.Lessons.Select(lesson => lesson.Title));
        Assert.Equal([copy.Lessons[1].Id, copy.Lessons[0].Id], copy.Videos.Select(video => video.LessonId));
        // one that points to a Título of another training is of none of these either
        var lost = (Week with { Videos = [First, Second with { LessonId = Guid.NewGuid() }] }).Copied();
        Assert.Equal([lost.Lessons[1].Id, lost.Lessons[0].Id], lost.Videos.Select(video => video.LessonId));
    }
}
