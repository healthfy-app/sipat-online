using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Catalog;
using SipatOnline.Learning.Application.Draws;
using SipatOnline.Learning.Application.Draws.Scheduling;
using SipatOnline.Learning.Application.Programs;
using SipatOnline.Learning.Domain.Draws;

namespace SipatOnline.Application.UnitTests.Learning.Draws;

/// <summary>A winner who is not there: whose absence is marked, seen from more than one screen.</summary>
public sealed class PickWinnerTests
{
    private static readonly Guid Company = Guid.NewGuid(), Training = Guid.NewGuid();
    private static readonly DateTimeOffset Now = new(2026, 12, 10, 15, 0, 0, Brasilia.Offset);
    private static readonly DrawPerson Ana = Person("Ana"), Bia = Person("Bia");

    [Fact]
    public async Task Said_absent_on_two_screens_a_winner_is_marked_once_and_who_was_drawn_after_them_stays()
    {
        var draws = new FakeDraws(WonByAna(Ana, Bia));

        var first = await PickAsync(draws, absent: true, Ana.PersonId);
        // the other screen still shows Ana
        var second = await PickAsync(draws, absent: true, Ana.PersonId);

        Assert.Equal([Bia.PersonId, Bia.PersonId], new[] { first, second }.Select(answer => answer.Value.Rounds[0].Winner!.PersonId));
        Assert.Equal([DrawPickKind.Winner, DrawPickKind.Absent, DrawPickKind.Winner], draws.Kept[0].Picks.Select(pick => pick.Kind));
    }

    [Fact]
    public async Task An_absence_that_does_not_say_whose_it_is_marks_nobody()
    {
        var draws = new FakeDraws(WonByAna(Ana, Bia));

        Assert.Equal(DrawErrors.AbsentUnknown, (await PickAsync(draws, absent: true, personId: null)).Error);
        Assert.Single(draws.Kept[0].Picks);
    }

    [Fact]
    public async Task The_last_one_of_the_urn_stays_marked_as_absent_and_nobody_is_left_to_draw()
    {
        var draws = new FakeDraws(WonByAna(Ana));

        Assert.Equal(PrizeDrawErrors.NobodyLeft, (await PickAsync(draws, absent: true, Ana.PersonId)).Error);
        Assert.Equal((Ana.PersonId, DrawPickKind.Absent), (draws.Kept[0].Picks[^1].PersonId, draws.Kept[0].Picks[^1].Kind));
    }

    /// <summary>A draw of one prize among these people, that Ana has just won.</summary>
    private static PrizeDraw WonByAna(params DrawPerson[] people) => new(
        Guid.NewGuid(), Company, Training, DrawMode.Company, DrawRule.Everyone, DrawChances.One, 1, [], DrawStatus.Running, Now, "admin", null,
        [.. people.Select(person => new DrawEntry(person.PersonId, null, 1, 1))], [new(0, 0, Ana.PersonId, DrawPickKind.Winner, Now, 0, 1, "admin")], [], "CODE", []);

    private static DrawPerson Person(string name) => new(Guid.NewGuid(), name, null, null, null);

    private static Task<Result<DrawView>> PickAsync(FakeDraws draws, bool absent, Guid? personId)
    {
        var directory = new FakeDrawDirectory(Ana, Bia) { Trainings = [], Units = [] };
        var actor = new LearningActor(new FakeTenantContext(Company), new FakeCurrentActor(PlatformRoles.ClientAdmin, Guid.NewGuid().ToString("D")));
        var changes = new AuditedChange(new FakeUnitOfWork([]), new FakeAuditTrail([]));
        var access = new DrawAccess(new FakeCompanyReach(CompanyReach.Administrator), actor, directory, draws, changes, new FixedClock(Now));
        var schedule = new DrawSchedule(new OneTraining(Now), new DayBoard(new FakeGrids([]), new ModelCheckpoints(new FakeCheckpoints([]), new FakeGames([]))));
        return new PickWinner(access, new DrawReading(directory, schedule))
            .HandleAsync(new PickWinnerCommand(draws.Kept[0].Id, 0, absent, personId), CancellationToken.None);
    }
}
