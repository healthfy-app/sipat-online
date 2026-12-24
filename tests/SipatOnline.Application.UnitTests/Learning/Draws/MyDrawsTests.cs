using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Draws.Live;
using SipatOnline.Learning.Application.Draws.Mine;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Catalog;
using SipatOnline.Learning.Domain.Draws;
using SipatOnline.Learning.Domain.Programs;

namespace SipatOnline.Application.UnitTests.Learning.Draws;

/// <summary>What a participant sees of the draws: the list of theirs, and the screen of one of them.</summary>
public sealed class MyDrawsTests
{
    private static readonly Guid Company = Guid.NewGuid(), Training = Guid.NewGuid(), Matriz = Guid.NewGuid(), Filial = Guid.NewGuid();
    private static readonly Guid[] Days = [Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()];
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, Brasilia.Offset);
    private static readonly DrawPerson Ana = new(Guid.NewGuid(), "Ana", Matriz, "Matriz", null);

    /// <summary>Ana finished the first two days of three.</summary>
    private readonly List<LearningParticipantProgress> rows = [Row(1, done: true), Row(2, done: true), Row(3, done: false)];
    private readonly Draws draws = new();

    [Fact]
    public async Task Each_draw_of_their_urn_is_a_card_with_whether_they_won()
    {
        var published = Draw(DrawStatus.Published) with
        {
            Mode = DrawMode.Unit,
            UnitIds = [Matriz],
            Entries = [new(Ana.PersonId, Matriz, 2, 2)],
            Picks = [new(0, 0, Ana.PersonId, DrawPickKind.Winner, Now, 0, 2, "admin")],
            PrizeNames = ["Bicicleta"],
        };
        draws.Kept.AddRange([published, Draw(DrawStatus.Running) with { UnitIds = [Filial] }, Draw(DrawStatus.Running), Draw(DrawStatus.Cancelled)]);

        var cards = (await List()).Value;

        Assert.Equal([published.Id, draws.Kept[2].Id], cards.Select(card => card.DrawId!.Value));
        var (won, running) = (cards[0], cards[1]);
        Assert.Equal((MyDrawStage.Published, true, 2, "Matriz", true, 1, "Bicicleta", 1, "CODE"),
            (won.Stage, won.InUrn, won.Chances, won.UnitName, won.Won, won.Prize!.Value, won.PrizeName, won.UrnPeople, won.UrnCode));
        Assert.Equal((MyDrawStage.Running, false, 0, null, false, null, 2, 3),
            (running.Stage, running.InUrn, running.Chances, running.UnitName, running.Won, running.Prize, running.DaysDone, running.DaysTotal));
        Assert.Empty(running.Winners);
    }

    [Fact]
    public async Task One_set_ahead_counts_the_days_up_to_its_own_and_tells_how_it_would_be_now()
    {
        draws.Kept.Add(Draw(DrawStatus.Scheduled) with { DayId = Days[1], Chances = DrawChances.PerDay });

        var card = Assert.Single((await List()).Value);

        Assert.Equal((MyDrawStage.Waiting, 2, 2, true, 2, null, 2, Now), (card.Stage, card.DaysDone, card.DaysTotal, card.InUrn, card.Chances, card.UrnCode, card.DayNumber!.Value, card.ScheduledAt!.Value));

        draws.Kept[0] = draws.Kept[0] with { DayId = Days[2] };
        card = Assert.Single((await List()).Value);
        Assert.Equal((2, 3, false, 0), (card.DaysDone, card.DaysTotal, card.InUrn, card.Chances));
    }

    [Fact]
    public async Task A_training_whose_draw_has_no_moment_yet_waits_once_and_one_they_were_not_given_is_not_told()
    {
        draws.Kept.AddRange([Draw(DrawStatus.Scheduled), Draw(DrawStatus.Scheduled) with { DayId = Guid.NewGuid() }]);

        var card = Assert.Single((await List()).Value);
        Assert.Equal((MyDrawStage.Waiting, null, 2, 3, false, 0), (card.Stage, card.DrawId, card.DaysDone, card.DaysTotal, card.InUrn, card.UrnPeople));

        rows.Clear();
        Assert.Empty((await List()).Value);
    }

    [Fact]
    public async Task The_screen_tells_them_their_days_their_chances_and_their_prize()
    {
        var published = Draw(DrawStatus.Published) with
        {
            Entries = [new(Ana.PersonId, Matriz, 2, 2)],
            Picks = [new(0, 0, Ana.PersonId, DrawPickKind.Winner, Now, 0, 2, "admin")],
        };
        var ahead = Draw(DrawStatus.Scheduled) with { DayId = Days[1], Chances = DrawChances.PerDay, Mode = DrawMode.Unit, UnitIds = [Matriz] };
        draws.Kept.AddRange([published, ahead]);

        Assert.Equal(new DrawLiveMine(2, 3, true, 2, 1, null, null), (await Live(published)).Value.Mine);
        Assert.Equal(new DrawLiveMine(2, 2, true, 2, null, null, "Matriz"), (await Live(ahead)).Value.Mine);
    }

    [Fact]
    public async Task The_screen_of_a_draw_that_is_not_theirs_or_is_not_told_yet_is_not_found()
    {
        PrizeDraw[] refused =
        [
            Draw(DrawStatus.Cancelled),
            Draw(DrawStatus.Scheduled),
            Draw(DrawStatus.Running) with { UnitIds = [Filial] },
            Draw(DrawStatus.Running) with { SipatEventId = Guid.NewGuid() },
        ];
        draws.Kept.AddRange(refused);

        foreach (var draw in refused) Assert.Equal(DrawErrors.NotFound, (await Live(draw)).Error);
        Assert.Equal(DrawErrors.NotFound, (await Live(Draw(DrawStatus.Running))).Error);
    }

    private static PrizeDraw Draw(DrawStatus status) => new(
        Guid.NewGuid(), Company, Training, DrawMode.Company, DrawRule.Completed, DrawChances.One, 1, [], status, Now.AddDays(-1),
        "admin", status == DrawStatus.Published ? Now : null, [], [], [], "CODE", [], Time: status == DrawStatus.Scheduled ? new TimeOnly(15, 0) : null);

    private static LearningParticipantProgress Row(int day, bool done) => new(
        Ana.PersonId, "ana", "Ana", Guid.NewGuid(), $"Dia {day}", Now, 1, done ? 1 : 0, done ? 100 : 0, done, SipatEventId: Training, DayPosition: day);

    private Task<Result<IReadOnlyList<MyDraw>>> List() =>
        new ListMyDraws(Actor, Reads, Directory, draws, new CompanyDrawsReading(Directory, draws, new DrawReading(Directory, Schedule), Schedule, new NoMemory()))
            .HandleAsync(new MyDrawsQuery(), CancellationToken.None);

    private Task<Result<DrawLive>> Live(PrizeDraw draw) =>
        new GetMyDrawLive(Actor, Reads, Directory, new NoMemory(),
                new DrawLiveReading(draws, Directory, Schedule, new DrawReading(Directory, Schedule), new NoMemory(), new FixedClock(Now)))
            .HandleAsync(new MyDrawLiveQuery(draw.Id), CancellationToken.None);

    private static LearningActor Actor => new(new FakeTenantContext(Company), new FakeCurrentActor(PlatformRoles.Participant, Ana.PersonId.ToString()));

    private static FakeDrawDirectory Directory => new(Ana) { Trainings = [new(Training, "SIPAT 2026", Now.AddDays(-5), Now.AddDays(5))] };

    private FakeParticipationReads Reads => new([.. rows]);

    /// <summary>The second day is today, and the third tomorrow.</summary>
    private static DrawSchedule Schedule
    {
        get
        {
            var trainings = new OneTraining(Now.AddDays(5));
            var grids = new FakeGrids([]);
            grids.Kept[trainings.CourseId] = TrainingGrid.Empty.WithDays(
                [.. Days.Select((day, index) => new ProgramDay(day, $"Dia {index + 1}", new DateOnly(2026, 12, 9 + index), null, [], []))]);
            return new DrawSchedule(trainings, new DayBoard(grids, new ModelCheckpoints(new FakeCheckpoints([]), new FakeGames([]))));
        }
    }

    /// <summary>The draws of the company, for the lists and for the screens.</summary>
    private sealed class Draws : IDrawOutlines, IDrawStore
    {
        public List<PrizeDraw> Kept { get; } = [];

        public Task<IReadOnlyList<DrawOutline>> OfCompanyAsync(Guid tenantId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<DrawOutline>>([.. Kept.Select(draw => new DrawOutline(draw, draw.Entries.Count))]);

        public Task<IReadOnlyDictionary<Guid, DrawEntry>> EntriesOfAsync(Guid tenantId, Guid personId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyDictionary<Guid, DrawEntry>>(
                Kept.SelectMany(draw => draw.Entries.Where(entry => entry.PersonId == personId).Select(entry => (draw.Id, entry))).ToDictionary());

        public Task<PrizeDraw?> FindAsync(Guid tenantId, Guid drawId, CancellationToken cancellationToken) => Task.FromResult(Kept.Find(draw => draw.Id == drawId));

        public Task HoldTrainingAsync(Guid sipatEventId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<PrizeDraw>> ListAsync(Guid tenantId, Guid sipatEventId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task AddAsync(PrizeDraw draw, IReadOnlyList<DrawPhoto> photos, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<DrawPhoto?> PhotoAsync(Guid tenantId, Guid drawId, int prize, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> TryAddPickAsync(Guid tenantId, Guid drawId, DrawPick pick, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> TryEndAsync(Guid tenantId, Guid drawId, DrawStatus end, DateTimeOffset? publishedAt, CancellationToken cancellationToken) => throw new NotSupportedException();
    }

    /// <summary>Nobody else is looking: each one reads.</summary>
    private sealed class NoMemory : IShortMemory
    {
        public Task<T?> KeptAsync<T>(string key, Func<T?, int> life, Func<CancellationToken, Task<T?>> read, CancellationToken cancellationToken)
            where T : class => read(cancellationToken);
    }
}
