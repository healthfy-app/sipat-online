using SipatOnline.Application.UnitTests.Learning.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Users;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Learning.Application;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Application.UnitTests.Learning.Ranking;

/// <summary>
/// A company with the ranking open. Twelve colleagues with no unit come first, then Ana (Norte, Solda), Caio (Sul, Solda)
/// and Bia (Norte, Pintura); Davi has no unit and made no point.
/// </summary>
internal sealed class RankingScene
{
    public static Guid North { get; } = Guid.NewGuid();

    public static Guid South { get; } = Guid.NewGuid();

    public static Guid Welding { get; } = Guid.NewGuid();

    public static Guid Painting { get; } = Guid.NewGuid();

    public static RankingPlayer Ana { get; } = Player("Ana Lima", 100, North, Welding);

    public static RankingPlayer Caio { get; } = Player("Caio Reis", 80, South, Welding);

    public static RankingPlayer Bia { get; } = Player("Bia Souza", 50, North, Painting);

    public static RankingPlayer Davi { get; } = Player("Davi Melo", 0);

    public Guid Company { get; } = Guid.NewGuid();

    public FakeRankingSettings Settings { get => field ??= new FakeRankingSettings(Journal); init; }

    public FakeRankingBoards Boards { get; init; } = new(Board([.. Enumerable.Range(1, 12).Select(number => Player($"Colega {number:00}", 1_000 + number)), Ana, Caio, Bia, Davi]));

    public FakeRankingFaces Faces { get; } = new();

    public FakeTenantContext Tenant => new(Company);

    public List<string> Journal { get; } = [];

    public FakeAuditTrail Audit => field ??= new FakeAuditTrail(Journal);

    public SaveRankingSettings Saving(FakeTenantContext tenant) => new(
        tenant, Settings, new AuditedChange(new FakeUnitOfWork(Journal), Audit), new AuditLines(FakeCurrentActor.Operator, tenant, TimeProvider.System));

    private RankingReading Reading => new(Boards, Faces);

    public static RankingPlayer Player(string name, int points, Guid? unit = null, Guid? sector = null) =>
        new(Guid.NewGuid(), name, unit, sector, points, points > 0 ? 3 : 0, points > 0 ? 1 : 0, points > 0 ? DateTimeOffset.UnixEpoch : null);

    public static RankingBoard Board(IReadOnlyList<RankingPlayer> players) => RankingBoard.Of(players,
        new Dictionary<Guid, string> { [North] = "Norte", [South] = "Sul" }, new Dictionary<Guid, string> { [Welding] = "Solda", [Painting] = "Pintura" });

    /// <summary>The ranking as this person sees it.</summary>
    public Task<Result<ParticipantRanking>> As(RankingPlayer player, RankingAsked? asked = null, CompanyReach? reach = null) =>
        new GetRanking(new LearningActor(Tenant, new FakeCurrentActor(PlatformRoles.Participant, player.Id.ToString())),
                new FakeCompanyReach(reach ?? CompanyReach.Collaborator), Settings, Reading)
            .HandleAsync(new GetRankingQuery(asked ?? new RankingAsked()), default);

    /// <summary>The ranking as the operation sees it, inside the company.</summary>
    public Task<Result<ParticipantRanking>> Previewed(RankingAsked? asked = null) =>
        new PreviewRanking(Tenant, Settings, Reading).HandleAsync(new PreviewRankingQuery(asked ?? new RankingAsked()), default);

    public async Task<CompanyRanking> OfCompany(GetCompanyRankingQuery query) =>
        (await new GetCompanyRanking(Tenant, Boards).HandleAsync(query, default)).Value;
}
