using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Engagement.Application.Chat;
using SipatOnline.Engagement.Application.Mutes;
using SipatOnline.Engagement.Domain.Chat;
using SipatOnline.Engagement.Domain.Mutes;

namespace SipatOnline.Application.UnitTests.Engagement;

/// <summary>The chat and the comments silence people by one rule, and what did not change leaves no line in the history.</summary>
public sealed class SetMuteTests
{
    private static readonly Guid Company = Guid.NewGuid();
    private static readonly Guid Me = Guid.NewGuid();
    private static readonly Guid Vera = Guid.NewGuid();
    private readonly FakeAuditTrail audit = new([]);
    private readonly Muted list = new([Me, Vera]);

    [Fact]
    public async Task Nobody_silences_themselves_and_who_already_was_lets_themselves_write_again()
    {
        Assert.Equal(ChatErrors.MuteSelf, (await SetAsync(Me, muted: true)).Error);
        Assert.Empty(audit.Records);

        list.People.Add(Me);
        Assert.True((await SetAsync(Me, muted: false)).IsSuccess);
        Assert.Empty(list.People);
    }

    [Fact]
    public async Task Someone_out_of_reach_is_not_found()
    {
        Assert.Equal(ChatErrors.NoPerson, (await SetAsync(Guid.NewGuid(), muted: true)).Error);
        Assert.Empty(audit.Records);
    }

    [Fact]
    public async Task Silencing_twice_is_one_line()
    {
        Assert.True((await SetAsync(Vera, muted: true)).IsSuccess);
        Assert.True((await SetAsync(Vera, muted: true)).IsSuccess);

        var line = Assert.Single(audit.Records);
        Assert.Equal((ChatAuditActions.PersonMuted, "user", Vera.ToString("D")), (line.Action, line.SubjectType, line.SubjectId));
        Assert.Equal((Me.ToString("D"), new TenantId(Company)), (line.ActorId, line.TenantId));
    }

    private Task<Result<Done>> SetAsync(Guid person, bool muted)
    {
        var clock = new FixedClock(DateTimeOffset.UnixEpoch);
        var lines = new AuditLines(new FakeCurrentActor(PlatformRoles.ClientAdmin, Me.ToString("D")), new FakeTenantContext(Company), clock);
        return new SetMute(list, new AuditedChange(new FakeUnitOfWork([]), audit), lines, clock).SetAsync(
            new MuteOrder(Company, Me, CompanyReach.Administrator, person, muted, null), new MuteRefusals(ChatErrors.MuteSelf, ChatErrors.NoPerson), CancellationToken.None);
    }

    private sealed class Muted(IReadOnlyCollection<Guid> company) : IMuteList
    {
        public HashSet<Guid> People { get; } = [];

        public Task<bool> ReachesAsync(Guid tenant, CompanyReach reach, Guid person, CancellationToken cancellationToken) => Task.FromResult(company.Contains(person));

        public Task<bool> SetAsync(MuteOrder order, DateTimeOffset now, CancellationToken cancellationToken) =>
            Task.FromResult(order.Muted ? People.Add(order.Person) : People.Remove(order.Person));
    }
}
