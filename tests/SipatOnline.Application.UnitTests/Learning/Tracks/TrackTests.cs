using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Domain.Tracks;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Tracks;

public sealed class TrackTests
{
    private readonly TrackScene scene = new();

    [Fact]
    public async Task A_new_day_starts_with_an_empty_draft()
    {
        var track = (await scene.CreateAsync(scene.Training)).Value;

        Assert.Equal(["begin", "track", "audit:learning.track.created", "commit"], scene.Journal);
        Assert.Equal(("admin-1", scene.Company, track.Id.ToString("D")), Line());
        var draft = (await scene.DraftAsync(track.Id)).Value;
        Assert.Equal((track.Id, 1, 0), (draft.TrackId, draft.RevisionNumber, draft.Lessons.Count));
        Assert.Equal(LearningErrors.SipatNotFound, (await scene.CreateAsync(Guid.NewGuid())).Error);
        Assert.Equal(LearningTrackErrors.TitleRequired, (await scene.CreateAsync(scene.Training, " ")).Error);
    }

    [Fact]
    public async Task A_video_goes_in_the_draft()
    {
        var track = scene.Day(published: false);

        var lesson = (await scene.AddLessonAsync(track.Id)).Value;

        Assert.Equal(["begin", "save", "audit:learning.lesson.added", "commit"], scene.Journal);
        Assert.Equal((lesson.Id, 1), (Assert.Single((await scene.DraftAsync(track.Id)).Value.Lessons).Id, lesson.Position));
    }

    [Fact]
    public async Task What_people_already_watch_does_not_change()
    {
        var track = scene.Day(published: true);

        Assert.Equal(LearningErrors.DraftNotFound, (await scene.AddLessonAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.DraftNotFound, (await scene.PublishAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.DraftNotFound, (await scene.DraftAsync(track.Id)).Error);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task Publishing_shows_the_draft_to_people()
    {
        var track = scene.Day(published: false, draftVideos: 1);

        var revision = (await scene.PublishAsync(track.Id)).Value;

        Assert.Equal((LearningTrackRevisionStatus.Published, revision.Id), (revision.Status, track.CurrentRevisionId));
        Assert.Equal(["begin", "save", "audit:learning.track.published", "commit"], scene.Journal);
    }

    [Fact]
    public async Task A_day_without_videos_is_not_published()
    {
        var track = scene.Day(published: false);

        Assert.Equal(LearningTrackRevisionErrors.Empty, (await scene.PublishAsync(track.Id)).Error);
        Assert.Null(track.CurrentRevisionId);
        Assert.Empty(scene.Journal);
    }

    [Fact]
    public async Task The_next_revision_starts_from_what_people_watch()
    {
        var track = scene.Day(published: true);

        var draft = (await scene.ReviseAsync(track.Id)).Value;

        Assert.Equal((2, 1), (draft.RevisionNumber, draft.Lessons.Count));
        Assert.Equal(["begin", "revision", "audit:learning.track.revision_created", "commit"], scene.Journal);
        // one draft at a time
        Assert.Equal(LearningErrors.DraftExists, (await scene.ReviseAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.PublishedRevisionNotFound, (await scene.ReviseAsync(scene.Day(published: false).Id)).Error);
    }

    [Fact]
    public async Task A_published_day_is_given_to_a_person_once()
    {
        var track = scene.Day(published: true);

        var assignment = (await scene.AssignAsync(track.Id, scene.Person)).Value;

        Assert.Equal((scene.Person, track.Id), (assignment.ParticipantId, assignment.TrackId));
        Assert.Equal(["begin", "assignment", "audit:learning.track.assigned", "commit"], scene.Journal);
        Assert.Equal(LearningErrors.AssignmentExists, (await scene.AssignAsync(track.Id, scene.Person)).Error);
        Assert.Equal(LearningErrors.ParticipantNotFound, (await scene.AssignAsync(track.Id, Guid.NewGuid())).Error);
        Assert.Equal(LearningErrors.TrackNotPublished, (await scene.AssignAsync(scene.Day(published: false, draftVideos: 1).Id, scene.Person)).Error);
        Assert.Equal(LearningErrors.TrackNotPublished, (await scene.AssignAsync(Guid.NewGuid(), scene.Person)).Error);
    }

    [Fact]
    public async Task The_days_of_a_training_that_ended_stay_as_they_were()
    {
        var ended = new TrackScene(ended: true);
        var published = ended.Day(published: true);
        var draft = ended.Day(published: false, draftVideos: 1);

        Assert.Equal(TrainingWindowErrors.Ended, (await ended.CreateAsync(ended.Training)).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await ended.AddLessonAsync(draft.Id)).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await ended.PublishAsync(draft.Id)).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await ended.ReviseAsync(published.Id)).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await ended.AssignAsync(published.Id, ended.Person)).Error);
        Assert.Empty(ended.Journal);
    }

    [Fact]
    public async Task Only_who_administrates_the_whole_company_makes_days()
    {
        var participant = new TrackScene(PlatformRoles.Participant);
        var track = participant.Day(published: true);

        Assert.Equal(LearningErrors.NotAdministrator, (await participant.CreateAsync(participant.Training)).Error);
        Assert.Equal(LearningErrors.NotAdministrator, (await participant.AddLessonAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.NotAdministrator, (await participant.PublishAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.NotAdministrator, (await participant.ReviseAsync(track.Id)).Error);
        Assert.Equal(LearningErrors.NotAdministrator, (await participant.AssignAsync(track.Id, participant.Person)).Error);
        Assert.Equal(LearningErrors.NotAdministrator, (await participant.DraftAsync(track.Id)).Error);
        Assert.Empty(participant.Journal);
    }

    private (string, TenantId?, string) Line()
    {
        var record = Assert.Single(scene.Audit.Records);
        return (record.ActorId, record.TenantId, record.SubjectId);
    }
}
