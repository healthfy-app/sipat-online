using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Board;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Draws.Urns;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Application.Reports;
using SipatOnline.Learning.Domain.Draws;
using SipatOnline.Sipats.Application.Window;

namespace SipatOnline.Application.UnitTests.Learning.Draws;

/// <summary>The people behind the numbers of an urn: of a draw that is only being chosen, and of one that started.</summary>
public sealed class UrnListsTests
{
    private static readonly Guid Company = Guid.NewGuid(), Training = Guid.NewGuid(), Matriz = Guid.NewGuid(), Filial = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, Brasilia.Offset);
    private static readonly DrawPerson Ana = Person("Ana", Matriz), Bia = Person("Bia", Matriz), Caio = Person("Caio", Filial), Davi = Person("Davi", null);

    /// <summary>Of three days: Ana and Davi finished them all, Bia two of them and Caio none.</summary>
    private readonly FakeParticipationReads reads = new([.. Days(Ana, 3), .. Days(Bia, 2), .. Days(Caio, 0), .. Days(Davi, 3)]);
    private readonly FakeDraws draws = new();
    private readonly FakeDrawDirectory directory = new(Ana, Bia, Caio, Davi)
    {
        Trainings = [new DrawTraining(Training, "SIPAT", Now, Now)],
        Units = [new DrawUnit(Matriz, "Matriz"), new DrawUnit(Filial, "Filial")],
    };

    [Theory]
    [InlineData(DrawRule.Completed, DrawChances.One, 2, 2)]
    [InlineData(DrawRule.Half, DrawChances.PerDay, 3, 8)]
    [InlineData(DrawRule.Everyone, DrawChances.PerDay, 4, 9)]
    public async Task Before_the_draw_they_are_the_people_the_preview_counts(DrawRule rule, DrawChances chances, int people, int tickets)
    {
        var counted = (await new PreviewDraw(Ahead(CompanyReach.Administrator), directory).HandleAsync(new DrawPreviewQuery(Training, rule, chances), CancellationToken.None)).Value.Units;
        var listed = await AheadAsync(CompanyReach.Administrator, rule, chances);

        Assert.Equal((people, tickets), (counted.Sum(unit => unit.Eligible), counted.Sum(unit => unit.Chances)));
        Assert.Equal((people, tickets), (listed.TotalCount, listed.Items.Sum(person => person.Chances)));
    }

    [Fact]
    public async Task Only_the_units_chosen_are_looked_at_and_of_them_the_ones_within_reach()
    {
        await AheadAsync(CompanyReach.Administrator, DrawRule.Everyone, DrawChances.One, Matriz);
        Assert.Equal(PeopleScope.Of([Matriz]).Key, reads.Scope!.Key);

        await AheadAsync(CompanyReach.Coordinator([Filial]), DrawRule.Everyone, DrawChances.One);
        Assert.Equal(PeopleScope.Of([Filial]).Key, reads.Scope!.Key);
    }

    [Fact]
    public async Task Once_it_started_they_are_the_urn_as_it_was_fixed_or_who_is_left_of_it_for_a_round()
    {
        var gone = Guid.NewGuid();
        var draw = Started([new DrawEntry(Ana.PersonId, Matriz, 3, 3), new DrawEntry(Bia.PersonId, Matriz, 1, 1), new DrawEntry(gone, Matriz, 2, 2)]);
        draws.Kept.Add(draw);

        var whole = await StartedAsync(CompanyReach.Administrator, draw.Id, null);
        var left = await StartedAsync(CompanyReach.Administrator, draw.Id, round: 1);

        Assert.Equal([("Ana", 3, true), (DrawWords.Gone, 2, false), ("Bia", 1, true)], whole.Value.Items.Select(person => (person.Person, person.Chances, person.IsActive)));
        // the first prize is Ana's: the second is among the others
        Assert.Equal(draw.Urn(draw.Rounds()[1]).Select(entry => entry.PersonId).Order(), left.Value.Items.Select(person => person.PersonId).Order());
        Assert.Equal((2, 0), (left.Value.TotalCount, (await StartedAsync(CompanyReach.Administrator, draw.Id, round: 9)).Value.TotalCount));
        Assert.Equal(DrawErrors.NotFound, (await StartedAsync(CompanyReach.Coordinator([Matriz]), draw.Id, null)).Error);
    }

    private async Task<Page<UrnPerson>> AheadAsync(CompanyReach reach, DrawRule rule, DrawChances chances, params Guid[] units) =>
        (await new ListUrnAhead(Ahead(reach)).HandleAsync(new UrnAheadQuery(Training, rule, chances, null, units, ListAsked.Of(null, null, null, null, null)), CancellationToken.None)).Value;

    private Task<Result<Page<UrnPerson>>> StartedAsync(CompanyReach reach, Guid drawId, int? round) =>
        new ListDrawUrn(Access(reach), directory).HandleAsync(new DrawUrnQuery(drawId, round, ListAsked.Of(null, null, null, "chances", true)), CancellationToken.None);

    private UrnAheadReading Ahead(CompanyReach reach)
    {
        var (tenant, training, clock) = (new FakeTenantContext(Company), new OneTraining(Now), new FixedClock(Now));
        var window = new TrainingWindow(new FakeCompanyAccess(null), new FakeCurrentActor(PlatformRoles.ClientAdmin, "admin"), clock);
        var schedule = new DrawSchedule(training, new DayBoard(new FakeGrids([]), new ModelCheckpoints(new FakeCheckpoints([]), new FakeGames([]))));
        return new UrnAheadReading(Access(reach), new ProgramAccess(tenant, training, window), new DrawUrn(new FakeReachedTrainings(), reads, directory), schedule);
    }

    private DrawAccess Access(CompanyReach reach)
    {
        var actor = new LearningActor(new FakeTenantContext(Company), new FakeCurrentActor(PlatformRoles.ClientAdmin, Guid.NewGuid().ToString("D")));
        return new DrawAccess(new FakeCompanyReach(reach), actor, directory, draws, new AuditedChange(new FakeUnitOfWork([]), new FakeAuditTrail([])), new FixedClock(Now));
    }

    /// <summary>A draw of the whole company with two prizes, the first of them won by whoever is first in the urn.</summary>
    private static PrizeDraw Started(DrawEntry[] urn) => new(
        Guid.NewGuid(), Company, Training, DrawMode.Company, DrawRule.Everyone, DrawChances.PerDay, 2, [], DrawStatus.Running, Now, "admin", null,
        urn, [new(0, 0, urn[0].PersonId, DrawPickKind.Winner, Now, 0, 1, "admin")], [], "CODE", []);

    private static DrawPerson Person(string name, Guid? unit) => new(Guid.NewGuid(), name, unit, null, null);

    private static IEnumerable<LearningParticipantProgress> Days(DrawPerson person, int done) => Enumerable.Range(1, 3).Select(day => new LearningParticipantProgress(
        person.PersonId, person.Name, person.Name, Guid.NewGuid(), "Dia", Now, 1, 0, 0, IsCompleted: day <= done, SipatEventId: Training, DayPosition: day));
}
