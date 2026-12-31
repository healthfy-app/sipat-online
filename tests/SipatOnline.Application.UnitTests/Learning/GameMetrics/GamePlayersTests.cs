using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application.GameMetrics;

namespace SipatOnline.Application.UnitTests.Learning.GameMetrics;

/// <summary>Who played a game.</summary>
public sealed class GamePlayersTests : IGamePlayers
{
    private static readonly ListAsked Everything = ListAsked.Of(null, null, null, null, null);
    private readonly List<(Guid Company, Guid Game, string Scope, Guid? Sector)> asked = [];

    [Fact]
    public async Task They_are_of_the_company_and_of_what_is_chosen_on_the_page()
    {
        var (company, game, unit, sector) = (Guid.NewGuid(), Guid.NewGuid(), PeopleScope.Of([Guid.NewGuid()]), Guid.NewGuid());

        var players = await new ListGamePlayers(new FakeTenantContext(company), this).HandleAsync(new(game, unit, sector, Everything), default);

        Assert.Equal("Ana Lima", Assert.Single(players.Value.Items).Person);
        Assert.Equal((company, game, unit.Key, sector), Assert.Single(asked));
    }

    [Fact]
    public async Task Outside_a_company_there_is_nobody() =>
        Refused.With(await new ListGamePlayers(new FakeTenantContext(null), this).HandleAsync(new(Guid.NewGuid(), PeopleScope.Everyone, null, Everything), default),
            "learning.tenant_required", ErrorKind.Validation);

    Task<Page<GamePlayer>> IGamePlayers.OfGameAsync(Guid companyId, Guid gameId, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken)
    {
        asked.Add((companyId, gameId, scope.Key, sectorId));
        return Task.FromResult(list.Page.Of([new GamePlayer(Guid.NewGuid(), "Ana Lima", "ana", null, null, 3, 100, DateTimeOffset.UnixEpoch)], 1));
    }
}
