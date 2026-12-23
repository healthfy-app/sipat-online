using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.Audiences;
using SipatOnline.Learning.Application.Distribution;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Tracks;

namespace SipatOnline.Application.UnitTests.Learning.Distribution;

/// <summary>A day a company did not have yet, made from a course and given to whom its training is for.</summary>
public sealed class TrackCreationTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Training = Guid.NewGuid();
    private static readonly Guid Minas = Guid.NewGuid();
    private readonly List<string> journal = [];
    private readonly FakeDistributionPeople people = new();
    private readonly PlatformCourseVideo video = DayScene.House("Abertura", DayScene.Quiz);
    private readonly FakeDistributedTracks tracks;
    private readonly FakeTrackStore given;
    private readonly FakeAuditTrail audit;

    public TrackCreationTests() =>
        (tracks, given, audit) = (new FakeDistributedTracks(journal), new FakeTrackStore(new TenantId(Company), journal), new FakeAuditTrail(journal));

    [Fact]
    public async Task The_day_is_published_with_a_lesson_for_each_video_in_the_Aula_it_sits_in()
    {
        var extra = DayScene.Extra("abc");
        var course = DayScene.Course([video, extra]) with { Lessons = [new PlatformCourseLesson(Guid.NewGuid(), "Aula 1", null, [video.Id])] };

        var created = await CreateAsync(course);

        var made = Assert.Single(tracks.Made);
        Assert.Equal((created.Value, course.Title, Training), (made.Track.Id, made.Track.Title, made.Track.SipatEventId));
        Assert.Equal((LearningTrackRevisionStatus.Published, made.Revision.Id), (made.Revision.Status, made.Track.CurrentRevisionId));
        Assert.Equal([(video.Title, "Aula 1", false), (extra.Title, null, true)],
            made.Content.Lessons.Select(lesson => (lesson.Lesson.Title, lesson.Section, lesson.Lesson.IsBonus)));
        Assert.Equal(made.Revision.Lessons, made.Content.Lessons.Select(lesson => lesson.Lesson));
        Assert.Equal([DayScene.Quiz], made.Content.Content.Modules.Select(game => game.Id));
    }

    [Fact]
    public async Task It_is_given_to_the_people_the_training_is_for_together_with_its_audit_line()
    {
        var (ana, bruno) = (new PlacedParticipant(Guid.NewGuid(), Minas, null), new PlacedParticipant(Guid.NewGuid(), null, null));
        people.People.AddRange([ana, bruno]);
        people.Audiences[Training] = new TrainingAudience([new AudienceTarget(Minas, null)]);

        var created = await CreateAsync(DayScene.Course([video]));

        Assert.Equal([(ana.Id, created.Value)], given.Assignments.Select(item => (item.ParticipantId, item.TrackId)));
        Assert.Equal(["begin", "day:add", "assignment", "audit:learning.course.distributed", "commit"], journal);
        Assert.Equal(("admin-1", Company, created.Value.ToString("D")),
            (audit.Records[0].ActorId, audit.Records[0].TenantId!.Value.Value, audit.Records[0].SubjectId));
    }

    [Fact]
    public async Task With_no_group_marked_it_is_for_the_whole_company()
    {
        people.People.AddRange([new PlacedParticipant(Guid.NewGuid(), Minas, null), new PlacedParticipant(Guid.NewGuid(), null, null)]);

        await CreateAsync(DayScene.Course([video]));

        Assert.Equal(people.People.Select(person => person.Id), given.Assignments.Select(item => item.ParticipantId));
    }

    [Fact]
    public async Task A_course_that_cannot_be_a_day_writes_nothing()
    {
        Assert.Equal(DistributionErrors.ActivitiesInvalid, (await CreateAsync(DayScene.Course([DayScene.House("Altura", Guid.NewGuid())]))).Error);
        Assert.Equal(LearningLessonErrors.TitleRequired, (await CreateAsync(DayScene.Course([video, video with { Title = " " }]))).Error);
        Assert.Equal(LearningTrackRevisionErrors.Empty, (await CreateAsync(DayScene.Course([]))).Error);
        Assert.Equal(LearningTrackErrors.TitleRequired, (await CreateAsync(DayScene.Course([video]) with { Title = " " })).Error);
        Assert.Empty(journal);
    }

    private Task<Result<Guid>> CreateAsync(PlatformCourse course) =>
        new TrackCreation(new CourseSnapshots(DayScene.Games()), tracks, given, people,
                new DistributionAudit(audit, FakeCurrentActor.Administrator, new FixedClock(DayScene.Now)), new FakeUnitOfWork(journal))
            .CreateAsync(Company, Training, course, default);
}
