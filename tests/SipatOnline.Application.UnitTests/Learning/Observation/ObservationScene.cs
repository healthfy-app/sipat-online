using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Learning.Fakes.Videos;
using SipatOnline.Application.UnitTests.Learning.Participation;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.Observation;
using SipatOnline.Learning.Application.Participation;
using SipatOnline.Learning.Application.Playback;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Participation;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Observation;

/// <summary>The operation inside a company with one published training, at noon in Brasília; the company has no term unless said otherwise.</summary>
internal sealed class ObservationScene
{
    private readonly TenantId company = new(Guid.NewGuid());
    private readonly FixedClock clock = new(ParticipationScene.Now);

    public ObservationScene() => Days = new FakeObservedDays(company);

    public FakeCurrentActor Who { get; init; } = FakeCurrentActor.Operator;

    public bool Inside { get; init; } = true;

    public CompanyAccess Term { get; init; } = CompanyAccess.Open;

    public bool PlanHasGames { get; init; } = true;

    /// <summary>What every day went out with.</summary>
    public DeliveredGames? Games { get; init; }

    public FakePlayableVideos Videos { get; init; } = new();

    private FakeObservedDays Days { get; }

    private ObservedCompany Company => new(new LearningActor(new FakeTenantContext(Inside ? company.Value : null), Who), Days,
        new TrainingWindow(new FakeCompanyAccess(Term), Who, clock), clock);

    /// <summary>Puts out a day of a training that ends in a week.</summary>
    public DeliveredDay PutOut(DateOnly? opensOn = null, DateTimeOffset? endsAt = null, params DeliveredLesson[] lessons)
    {
        var day = ParticipationScene.Day(lessons) with
        {
            TenantId = company,
            Place = new DayPlace("Segunda", Days.Days.Count + 1, 1, ParticipationScene.Today, opensOn),
            Training = new DayTraining("SIPAT 2027", ParticipationScene.Now.AddDays(-1), endsAt ?? ParticipationScene.Now.AddDays(7), "Published",
                new DayCover(Guid.NewGuid(), DateTimeOffset.FromUnixTimeMilliseconds(7))),
        };
        Days.Days.Add(day);
        return day;
    }

    public Task<Result<LearningHome>> HomeAsync() => new GetObservedHome(Company, clock).HandleAsync(new(), CancellationToken.None);

    public Task<Result<LearningExperience>> DayAsync(Guid trackId) => new GetObservedDay(Company, clock).HandleAsync(new(trackId), CancellationToken.None);

    public Task<Result<LearningActivities>> GamesAsync(Guid trackId) =>
        new GetObservedGames(Company, new FakeDeliveredGames(Games), new FakeProgramPlan { HasGames = PlanHasGames }).HandleAsync(new(trackId), CancellationToken.None);

    public Task<Result<VideoMedia>> VideoAsync(Guid trackId, Guid lessonId) =>
        new GetObservedVideo(Company, new CatalogMedia(Videos, new PlaybackSources(new FakeVideoStorage(), new PlaybackOptions())))
            .HandleAsync(new(trackId, lessonId), CancellationToken.None);
}
