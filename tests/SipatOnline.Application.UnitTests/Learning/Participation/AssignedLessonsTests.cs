using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

public sealed class AssignedLessonsTests
{
    private static readonly DateOnly Tomorrow = ParticipationScene.Today.AddDays(1);
    private static readonly DateTimeOffset Yesterday = ParticipationScene.Now.AddDays(-1);

    [Fact]
    public async Task A_video_of_a_day_of_theirs_is_found()
    {
        var scene = new ParticipationScene();
        var lesson = scene.GiveLesson();

        var found = await scene.Lessons.FindAsync(lesson.TrackId, lesson.LessonId, CancellationToken.None);

        Assert.Equal(new AssignedLesson(scene.Participant, lesson), found.Value);
    }

    [Fact]
    public async Task One_that_is_not_theirs_is_as_if_it_did_not_exist()
    {
        var scene = new ParticipationScene();
        var lesson = scene.GiveLesson();

        Assert.Equal(LearningErrors.LessonNotFound, await Refused(scene, lesson with { TrackId = Guid.NewGuid() }));
        Assert.Equal(LearningErrors.LessonNotFound, await Refused(scene, lesson with { LessonId = Guid.NewGuid() }));
    }

    [Fact]
    public async Task An_ended_training_is_said_before_a_day_that_did_not_open_and_that_before_an_extra()
    {
        var term = new ParticipationScene { Term = ParticipationScene.WithTerm };

        Assert.Equal(TrainingWindowErrors.Ended, await Refused(term, term.GiveLesson(isBonus: true, Tomorrow, Yesterday)));
        Assert.Equal(LearningErrors.DayClosed(Tomorrow), await Refused(term, term.GiveLesson(isBonus: true, Tomorrow)));
        Assert.Equal(BonusLesson.Refused, await Refused(term, term.GiveLesson(isBonus: true)));
    }

    [Fact]
    public async Task Without_a_term_a_training_that_ended_still_plays()
    {
        var scene = new ParticipationScene();
        var lesson = scene.GiveLesson(endsAt: Yesterday);

        Assert.True((await scene.Lessons.FindAsync(lesson.TrackId, lesson.LessonId, CancellationToken.None)).IsSuccess);
    }

    [Fact]
    public async Task Only_a_participant_watches()
    {
        var scene = new ParticipationScene { Role = PlatformRoles.ClientAdmin };

        Assert.Equal(LearningErrors.NotParticipant, await Refused(scene, scene.GiveLesson()));
    }

    private static async Task<DomainError> Refused(ParticipationScene scene, LearningLessonContext lesson) =>
        (await scene.Lessons.FindAsync(lesson.TrackId, lesson.LessonId, CancellationToken.None)).Error;
}
