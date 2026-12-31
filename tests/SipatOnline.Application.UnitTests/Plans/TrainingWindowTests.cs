using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Application.Plans;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Sipats.Application.Window;
using SipatOnline.Sipats.Contracts;

namespace SipatOnline.Application.UnitTests.Plans;

/// <summary>
/// The window of a company's trainings: one that ended stays as it was, and none ends after the company's last open day.
/// The operation is never refused.
/// </summary>
public sealed class TrainingWindowTests
{
    // 12:00 in Brasília, on the 10th
    private static readonly DateTimeOffset Now = new(2027, 3, 10, 15, 0, 0, TimeSpan.Zero);

    // the company is open until the 20th, inclusive
    private static readonly CompanyAccess Term = new(new DateOnly(2027, 3, 20));

    private static readonly DateTimeOffset EndedYesterday = new(2027, 3, 10, 0, 0, 0, TimeSpan.Zero);

    // its last day is today, the 10th: the panel saves the UTC midnight after it, 21:00 of the 10th in Brasília
    private static readonly DateTimeOffset EndsTomorrow = new(2027, 3, 11, 0, 0, 0, TimeSpan.Zero);

    // the Brasília midnight that begins the 11th, when a training whose last day is the 10th is over
    private static readonly DateTimeOffset MidnightAfterToday = new(2027, 3, 11, 3, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task Operator_is_never_refused()
    {
        var window = Window(Term, FakeCurrentActor.Operator);

        Assert.Null(await window.RefuseFrozenAsync(EndedYesterday, CancellationToken.None));
        Assert.Null(await window.RefuseEndAsync(new DateTimeOffset(2027, 6, 1, 0, 0, 0, TimeSpan.Zero), CancellationToken.None));
    }

    [Fact]
    public async Task No_term_never_refuses()
    {
        var window = Window(CompanyAccess.Open, FakeCurrentActor.Administrator);

        Assert.Null(await window.RefuseFrozenAsync(EndedYesterday, CancellationToken.None));
        Assert.Null(await window.RefuseEndAsync(new DateTimeOffset(2030, 1, 1, 0, 0, 0, TimeSpan.Zero), CancellationToken.None));
    }

    [Fact]
    public async Task Ended_training_is_refused_for_the_company()
    {
        var window = Window(Term, FakeCurrentActor.Administrator);

        var refused = await window.RefuseFrozenAsync(EndedYesterday, CancellationToken.None);

        Assert.NotNull(refused);
        Assert.Equal("sipat.training_ended", refused.Code);
        Assert.Equal(ErrorKind.Forbidden, refused.Kind);
        // it is frozen from the Brasília midnight after its last day, not at 21:00 of that day nor a day later
        Assert.Null(await Window(Term, FakeCurrentActor.Administrator, at: EndsTomorrow).RefuseFrozenAsync(EndsTomorrow, CancellationToken.None));
        Assert.NotNull(await Window(Term, FakeCurrentActor.Administrator, at: MidnightAfterToday).RefuseFrozenAsync(EndsTomorrow, CancellationToken.None));
    }

    [Fact]
    public async Task Running_training_is_not_refused()
    {
        var window = Window(Term, FakeCurrentActor.Administrator);

        Assert.Null(await window.RefuseFrozenAsync(EndsTomorrow, CancellationToken.None));
        // ending on the company's last open day is ending at the midnight after it
        Assert.Null(await window.RefuseEndAsync(new DateTimeOffset(2027, 3, 21, 0, 0, 0, TimeSpan.Zero), CancellationToken.None));
    }

    [Fact]
    public async Task End_after_the_term_is_refused_with_the_date()
    {
        var window = Window(Term, FakeCurrentActor.Administrator);

        var refused = await window.RefuseEndAsync(new DateTimeOffset(2027, 3, 22, 0, 0, 0, TimeSpan.Zero), CancellationToken.None);

        Assert.NotNull(refused);
        Assert.Equal("sipat.training_after_access", refused.Code);
        Assert.Equal(ErrorKind.Conflict, refused.Kind);
        Assert.Equal("O treinamento precisa terminar até 20/03/2027, o último dia da SIPAT da empresa.", refused.Message);
    }

    [Fact]
    public async Task Participants_lists_leave_out_what_ended_only_with_a_term()
    {
        var participant = new FakeCurrentActor(PlatformRoles.Participant, "participant-1");

        // what ends at or before the Brasília midnight that began today is left out
        Assert.Equal(new TrainingFreeze(true, new DateTimeOffset(2027, 3, 10, 3, 0, 0, TimeSpan.Zero)), await Window(Term, participant).FreezeAsync(CancellationToken.None));
        Assert.Equal(TrainingFreeze.None, await Window(CompanyAccess.Open, participant).FreezeAsync(CancellationToken.None));
        Assert.Equal(TrainingFreeze.None, await Window(Term, FakeCurrentActor.Operator).FreezeAsync(CancellationToken.None));
    }

    /// <summary>The operation leaves nothing out of its own lists, and still knows what is out of theirs.</summary>
    [Fact]
    public async Task What_the_participants_no_longer_see_is_the_same_whoever_asks()
    {
        var participant = new FakeCurrentActor(PlatformRoles.Participant, "participant-1");

        Assert.Equal(await Window(Term, participant).FreezeAsync(CancellationToken.None),
            await Window(Term, FakeCurrentActor.Operator).ParticipantsFreezeAsync(CancellationToken.None));
        Assert.Equal(TrainingFreeze.None, await Window(CompanyAccess.Open, FakeCurrentActor.Operator).ParticipantsFreezeAsync(CancellationToken.None));
    }

    [Fact]
    public async Task Participant_is_refused_an_ended_training_from_the_brasilia_midnight_after_its_last_day()
    {
        var participant = new FakeCurrentActor(PlatformRoles.Participant, "participant-1");

        var refused = await Window(Term, participant, at: MidnightAfterToday).RefuseFrozenAsync(EndsTomorrow, CancellationToken.None);

        Assert.Equal("sipat.training_ended", refused?.Code);
        Assert.Equal(ErrorKind.Forbidden, refused?.Kind);
        Assert.Null(await Window(Term, participant).RefuseFrozenAsync(EndsTomorrow, CancellationToken.None));
        Assert.Null(await Window(Term, participant, at: MidnightAfterToday.AddTicks(-1)).RefuseFrozenAsync(EndsTomorrow, CancellationToken.None));
        Assert.Null(await Window(CompanyAccess.Open, participant).RefuseFrozenAsync(EndedYesterday, CancellationToken.None));
    }

    private static TrainingWindow Window(CompanyAccess access, ICurrentActor actor, DateTimeOffset? at = null) =>
        new(new FixedAccess(access), actor, new FixedClock(at ?? Now));

    private sealed class FixedAccess(CompanyAccess access) : ICompanyAccessReader
    {
        public Task<CompanyAccess> GetAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<CompanyAccess> CurrentAsync(CancellationToken cancellationToken) => Task.FromResult(access);

        public Task<string> NameAsync(Guid tenantId, CancellationToken cancellationToken) => Task.FromResult("Empresa Boreal");
    }
}
