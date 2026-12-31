using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Application.UnitTests.Learning.Videos;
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
    public async Task The_operation_sees_them_of_every_company_and_nobody_else_does()
    {
        var game = Guid.NewGuid();

        var players = await new ListLibraryGamePlayers(new VideoScene().Access, this).HandleAsync(new(game, Everything), default);
        var refused = await new ListLibraryGamePlayers(new VideoScene(game).Access, this).HandleAsync(new(game, Everything), default);

        Assert.Equal((game, "Aurora"), (players.Value.Items[0].CompanyId, players.Value.Items[0].Company));
        Assert.False(refused.IsSuccess);
    }

    [Fact]
    public async Task Outside_a_company_there_is_nobody() =>
        Refused.With(await new ListGamePlayers(new FakeTenantContext(null), this).HandleAsync(new(Guid.NewGuid(), PeopleScope.Everyone, null, Everything), default),
            "learning.tenant_required", ErrorKind.Validation);

    Task<Page<LibraryGamePlayer>> IGamePlayers.InEveryCompanyAsync(Guid gameId, ListAsked list, CancellationToken cancellationToken) =>
        Task.FromResult(list.Page.Of([new LibraryGamePlayer(Guid.NewGuid(), "Ana Lima", "ana", gameId, "Aurora", 3, 100, DateTimeOffset.UnixEpoch)], 1));

    Task<Page<GamePlayer>> IGamePlayers.OfGameAsync(Guid companyId, Guid gameId, PeopleScope scope, Guid? sectorId, ListAsked list, CancellationToken cancellationToken)
    {
        asked.Add((companyId, gameId, scope.Key, sectorId));
        return Task.FromResult(list.Page.Of([new GamePlayer(Guid.NewGuid(), "Ana Lima", "ana", null, null, 3, 100, DateTimeOffset.UnixEpoch)], 1));
    }
}
