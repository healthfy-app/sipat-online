using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Learning.Domain.Progress;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Participation;

/// <summary>A participant and the days they were given, at noon in Brasília; the company has no term unless said otherwise.</summary>
internal sealed class ParticipationScene
{
    public static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    public static readonly DateOnly Today = new(2027, 3, 10);

    /// <summary>A company whose time of use is not over, and whose trainings that ended are.</summary>
    public static readonly CompanyAccess WithTerm = new(Today.AddDays(30));

    public ParticipationScene() => Days = new FakeDeliveredDays(Participant);

    public LearningParticipant Participant { get; } = new(Guid.NewGuid(), new TenantId(Guid.NewGuid()));

    public string Role { get; init; } = PlatformRoles.Participant;

    public CompanyAccess Term { get; init; } = CompanyAccess.Open;

    public SteppedClock Clock { get; } = new(Now);

    public FakeDeliveredDays Days { get; }

    public FakeLateDays Late { get; } = new();

    public LearningActor Actor => new(new FakeTenantContext(Participant.Tenant.Value), Who);

    public TrainingWindow Window => new(new FakeCompanyAccess(Term), Who, Clock);

    public AssignedLessons Lessons => new(Actor, Days, Window, Clock);

    public AssignedTracks Tracks => new(Actor, Days, Window);

    private FakeCurrentActor Who => new(Role, Participant.Id.ToString());

    /// <summary>Gives the participant a day of a training that ends in a week.</summary>
    public DeliveredDay Give(DateOnly? opensOn = null, DateTimeOffset? endsAt = null, params DeliveredLesson[] lessons)
    {
        var day = Day(lessons) with
        {
            Place = new DayPlace("Segunda", Days.Days.Count + 1, 1, Today, opensOn),
            Training = new DayTraining("SIPAT 2027", Now.AddDays(-1), endsAt ?? Now.AddDays(7), "Published", null),
        };
        Days.Days.Add(day);
        return day;
    }

    /// <summary>Gives the participant a video, on its own, of a day.</summary>
    public LearningLessonContext GiveLesson(bool isBonus = false, DateOnly? opensOn = null, DateTimeOffset? endsAt = null, string reference = "catalog:x")
    {
        var lesson = new LearningLessonContext(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), reference, 100_000, isBonus, opensOn, endsAt ?? Now.AddDays(7));
        Days.Lessons.Add(lesson);
        return lesson;
    }

    public static DeliveredDay Day(params DeliveredLesson[] lessons) =>
        new(new TenantId(Guid.NewGuid()), Guid.NewGuid(), Guid.NewGuid(), "Dia 1", null, Guid.NewGuid(), 1, new DayPlace(null, null, null, null, null), null, lessons);

    public static DeliveredLesson Lesson(string reference = "catalog:x", long duration = 100_000, bool isBonus = false, LearningProgress? progress = null) =>
        new(Guid.NewGuid(), "Vídeo", null, 1, duration, null, isBonus, reference, null, progress);

    /// <summary>How far the participant is in a video of <paramref name="duration"/>: watched from the start up to <paramref name="until"/>.</summary>
    public LearningProgress Watched(long until, long duration = 100_000, LearningLessonContext? of = null)
    {
        var video = new WatchedLesson(Participant.Tenant, Participant.Id, of?.TrackId ?? Guid.NewGuid(), of?.RevisionId ?? Guid.NewGuid(),
            of?.LessonId ?? Guid.NewGuid(), duration, 90);
        var progress = LearningProgress.Start(video, Now.AddMinutes(-10)).Value;
        if (until > 0) Assert.True(progress.RecordVerifiedRange(0, until, Now.AddMinutes(-5)).IsSuccess);
        return progress;
    }
}
