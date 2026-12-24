using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Quality;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Learning.Domain.Quality;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Quality;

public sealed class RecordPlaybackQualityTests
{
    private readonly ParticipationScene scene = new() { Term = ParticipationScene.WithTerm };
    private readonly Store store = new();

    [Fact]
    public async Task Keeps_how_the_video_played_for_who_is_signed_in()
    {
        var lesson = scene.GiveLesson();

        var recorded = await Record(Of(lesson, PlaybackDevice.Phone, PlaybackErrorKind.Network));

        Assert.True(recorded.IsSuccess);
        var (company, person, report) = Assert.Single(store.Kept);
        Assert.Equal((scene.Participant.Tenant.Value, scene.Participant.Id), (company, person));
        Assert.Equal((lesson.LessonId, PlaybackDevice.Phone, PlaybackErrorKind.Network), (report.Session.LessonId, report.Viewer.Device, report.Flow.ErrorKind));
    }

    [Fact]
    public async Task A_video_that_is_not_theirs_ended_or_is_an_extra_records_nothing()
    {
        var lesson = scene.GiveLesson();
        var ended = scene.GiveLesson(isBonus: true, endsAt: ParticipationScene.Now.AddDays(-1));
        var extra = scene.GiveLesson(isBonus: true);
        var closed = scene.GiveLesson(opensOn: ParticipationScene.Today.AddDays(1));

        Assert.Equal(LearningErrors.LessonNotFound, (await Record(Of(lesson) with { TrackId = Guid.NewGuid() })).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await Record(Of(ended))).Error);
        Assert.Equal(ProgramDayErrors.Closed(ParticipationScene.Today.AddDays(1)), (await Record(Of(closed))).Error);
        Assert.Equal(BonusLessonErrors.Refused, (await Record(Of(extra))).Error);
        Assert.Empty(store.Kept);
    }

    [Fact]
    public async Task A_report_that_makes_no_sense_is_refused()
    {
        var recorded = await Record(Of(scene.GiveLesson()) with { Picture = new PlaybackPicture("4k", 0) });

        Assert.Equal(PlaybackQualityReportErrors.Invalid, recorded.Error);
        Assert.Empty(store.Kept);
    }

    [Fact]
    public async Task A_report_with_the_id_of_someone_else_s_is_refused()
    {
        var lesson = scene.GiveLesson();
        store.IsOfAnother = true;

        Assert.Equal(PlaybackQualityReportErrors.Invalid, (await Record(Of(lesson))).Error);
    }

    /// <summary>Two minutes of this video, played as it should.</summary>
    private static RecordPlaybackQualityCommand Of(LearningLessonContext lesson, PlaybackDevice device = PlaybackDevice.Desktop, PlaybackErrorKind? error = null) => new(
        lesson.TrackId, Guid.NewGuid(),
        new PlayedSession(lesson.LessonId, Guid.NewGuid(), ParticipationScene.Now.AddMinutes(-3), 180),
        new PlaybackFlow(900, false, 0, 0, 120_000, error),
        new PlaybackPicture("720p", 0),
        new PlaybackViewer(device, "4g", 8.5),
        new PlaybackDelivery(null, null));

    private Task<Result<Done>> Record(RecordPlaybackQualityCommand report) =>
        new RecordPlaybackQuality(scene.Lessons, store, scene.Clock).HandleAsync(report, CancellationToken.None);

    private sealed class Store : IPlaybackQualityStore
    {
        public List<(Guid Company, Guid Person, PlaybackQualityReport Report)> Kept { get; } = [];

        public bool IsOfAnother { get; set; }

        public Task<bool> UpsertAsync(Guid tenantId, Guid participantId, PlaybackQualityReport report, CancellationToken cancellationToken)
        {
            Kept.Add((tenantId, participantId, report));
            return Task.FromResult(!IsOfAnother);
        }
    }
}
