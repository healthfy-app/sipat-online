using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Games;
using SipatOnline.Learning.Domain.Programs;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Tests.Learning;

namespace SipatOnline.Application.UnitTests.Learning.Activities;

public sealed class SaveActivityTests
{
    private static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Participant = Guid.NewGuid();
    private static readonly Guid Lesson = Guid.NewGuid();
    private static readonly GameModule Quiz = MadeUpGames.Quiz(2);

    [Fact]
    public async Task Keeps_the_attempt_of_the_game_the_page_showed()
    {
        var store = Day(MadeUpGames.Between("placement-0", MadeUpGames.Memory()), MadeUpGames.Between("placement-1", Quiz));

        var saved = await Outcome(store, new(Guid.NewGuid(), "placement-0", ActivityOutcomes.Completed, Score: 80, Answers: [new(0, true, 0)], GameId: Quiz.Id));

        Assert.True(saved.IsSuccess);
        var (activity, attempt) = Assert.Single(store.Attempts);
        Assert.Equal(("placement-1", 80), (activity.Id, attempt.Score));
        Assert.Equal(new LearningParticipant(Participant, new(Company)), store.Asked);
    }

    /// <summary>An answer is kept by the place of its game: the day is held before its games are read, and until the answer is in.</summary>
    [Fact]
    public async Task The_day_does_not_change_under_an_answer()
    {
        var (answered, liked) = (Day(MadeUpGames.Between("placement-0", Quiz)), Day(MadeUpGames.Between("placement-0", Quiz)));

        await Outcome(answered, new(Guid.NewGuid(), "placement-0", ActivityOutcomes.Completed));
        await Reaction(liked, new(Guid.NewGuid(), "placement-0", true));

        Assert.Equal(["begin", "day", "games", "attempt", "commit"], answered.Journal);
        Assert.Equal(["begin", "day", "games", "reaction", "commit"], liked.Journal);
    }

    [Fact]
    public async Task A_skipped_game_keeps_no_points()
    {
        var store = Day(MadeUpGames.Between("placement-0", Quiz));

        await Outcome(store, new(Guid.NewGuid(), "placement-0", ActivityOutcomes.Skipped, Score: 80, Stars: 3, Answers: [new(0, true, 0)]));

        Assert.Same(GameAttempt.Skipped, Assert.Single(store.Attempts).Attempt);
    }

    [Theory]
    [InlineData("placement-0", "won")]
    [InlineData("placement-7", ActivityOutcomes.Completed)]
    public async Task Refuses_an_outcome_or_a_place_that_does_not_exist(string place, string outcome)
    {
        var store = Day(MadeUpGames.Between("placement-0", Quiz));

        Assert.Equal(ActivityErrors.OutcomeInvalid, (await Outcome(store, new(Guid.NewGuid(), place, outcome))).Error);
        Assert.Empty(store.Attempts);
    }

    [Fact]
    public async Task The_page_is_told_when_the_day_changed_under_it()
    {
        var store = Day(MadeUpGames.InVideo("checkpoint-0-0", Quiz, Lesson));

        // the game left the day
        Assert.Equal(ActivityErrors.Stale, (await Outcome(store,
            new(Guid.NewGuid(), "checkpoint-0-0", ActivityOutcomes.Completed, GameId: Guid.NewGuid()))).Error);
        // the place now is of another video
        Assert.Equal(ActivityErrors.Stale, (await Outcome(store,
            new(Guid.NewGuid(), "checkpoint-0-0", ActivityOutcomes.Completed, LessonId: Guid.NewGuid()))).Error);
        Assert.Empty(store.Attempts);
    }

    [Fact]
    public async Task Keeps_what_was_said_of_the_game_even_when_it_is_taken_back()
    {
        var store = Day(MadeUpGames.Between("placement-0", Quiz));

        await Reaction(store, new(Guid.NewGuid(), "placement-0", true));
        await Reaction(store, new(Guid.NewGuid(), "placement-0", null));

        Assert.Equal([true, null], store.Reactions.Select(item => item.Liked));
        Assert.Equal(ActivityErrors.Unknown, (await Reaction(store, new(Guid.NewGuid(), "placement-7", true))).Error);
    }

    [Fact]
    public async Task Only_a_participant_with_the_day_plays_it()
    {
        var nobody = new FakeActivityStore(null);
        Assert.Equal(ActivityErrors.DayNotFound, (await Activities(nobody).FindAsync(Guid.NewGuid(), CancellationToken.None)).Error);

        var administrator = Activities(Day(), new FakeCurrentActor(PlatformRoles.ClientAdmin, Participant.ToString()));
        Assert.Equal(LearningErrors.NotParticipant, (await administrator.FindAsync(Guid.NewGuid(), CancellationToken.None)).Error);
    }

    [Fact]
    public async Task An_ended_training_is_refused_before_a_day_that_did_not_open()
    {
        var tomorrow = DateOnly.FromDateTime(Now.UtcDateTime).AddDays(1);
        var term = new CompanyAccess(tomorrow.AddDays(30));
        var closed = new FakeActivityStore(new LearningActivities(Guid.NewGuid(), [], tomorrow, Now.AddDays(5)));
        var ended = new FakeActivityStore(new LearningActivities(Guid.NewGuid(), [], tomorrow, Now.AddDays(-5)));

        Assert.Equal(ProgramDayErrors.Closed(tomorrow), (await Activities(closed, access: term).FindAsync(Guid.NewGuid(), CancellationToken.None)).Error);
        Assert.Equal(TrainingWindowErrors.Ended, (await Activities(ended, access: term).FindAsync(Guid.NewGuid(), CancellationToken.None)).Error);
    }

    private static FakeActivityStore Day(params LearningActivity[] games) => new(new LearningActivities(Guid.NewGuid(), games));

    private static Task<Result<Done>> Outcome(FakeActivityStore store, SaveActivityOutcomeCommand command) =>
        new SaveActivityOutcome(Activities(store), store, new FakeUnitOfWork(store.Journal)).HandleAsync(command, CancellationToken.None);

    private static Task<Result<Done>> Reaction(FakeActivityStore store, SaveActivityReactionCommand command) =>
        new SaveActivityReaction(Activities(store), store, new FakeUnitOfWork(store.Journal)).HandleAsync(command, CancellationToken.None);

    private static ParticipantActivities Activities(FakeActivityStore store, FakeCurrentActor? actor = null, CompanyAccess? access = null)
    {
        actor ??= new FakeCurrentActor(PlatformRoles.Participant, Participant.ToString());
        var clock = new FixedClock(Now);
        return new(new LearningActor(new FakeTenantContext(Company), actor), store, new TrainingWindow(new FakeCompanyAccess(access), actor, clock), new FakeProgramPlan(), clock);
    }
}
