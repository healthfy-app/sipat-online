using System.Net;
using System.Text.Json;
using SipatOnline.Api.Middleware;
using SipatOnline.IntegrationTests.Support;
using static SipatOnline.IntegrationTests.Learning.Ranking.RankingScenario;

namespace SipatOnline.IntegrationTests.Learning.Ranking;

// inside the namespace, so that its Catalog constant wins over the Learning.Catalog namespace
using static SipatOnline.IntegrationTests.Support.CatalogCalls;

/// <summary>The games ranking as each one sees it: a participant, the administrator of the company and the operation.</summary>
public sealed class RankingApiTests
{
    private const string Ranking = "/api/learning/ranking", Company = "/api/admin/learning/ranking";

    [DockerFact]
    public async Task A_participant_sees_the_first_ones_and_who_is_around_them()
    {
        await using var scenario = await RankingScenario.StartAsync();
        using var ana = await scenario.SignInAsync("ana");
        object Head(string by = "people", string scope = "all", string period = "all") => new
        {
            visible = true,
            showGroups = true,
            prize = (string?)null,
            by,
            scope,
            period,
            myUnit = "Norte",
            mySector = "Solda",
            canScopeUnit = true,
            canScopeSector = true,
            hasUnits = true,
            hasSectors = true
        };

        // the whole company: the first ten, and further down they and their neighbours; nobody without a point is placed
        var everyone = await Get(ana, Ranking);
        AssertSame(Head(), everyone.GetProperty("head"));
        AssertSame(new { position = 11, points = 100, stars = 3, games = 1, avatar = AnaLook, ahead = new { name = "Colega 01", points = 210 } }, everyone.GetProperty("me"));
        Assert.Equal((13, 15), (everyone.GetProperty("ranked").GetInt32(), everyone.GetProperty("participants").GetInt32()));
        Assert.Equal(Enumerable.Range(1, 12), Positions(everyone));
        AssertSame(new { position = 12, name = "Caio Reis", unit = "Sul", sector = "Solda", points = 80, stars = 3, picture = (string?)null, avatar = (string?)null, isMe = false },
            everyone.GetProperty("people").EnumerateArray().Last());
        Assert.Equal(Enumerable.Range(1, 13), Positions(await Get(ana, $"{Ranking}?top=500")));

        // their unit, with the pictures and the characters of who is in it; and what they made ten days ago is not of this week
        var unit = await Get(ana, $"{Ranking}?scope=unit");
        AssertSame(Head(scope: "unit"), unit.GetProperty("head"));
        AssertSame(new object[]
        {
            new { position = 1, name = "Ana Lima", unit = "Norte", sector = "Solda", points = 100, stars = 3, picture = (string?)null, avatar = AnaLook, isMe = true },
            new { position = 2, name = "Bia Souza", unit = "Norte", sector = "Pintura", points = 50, stars = 2, picture = $"/api/profile/picture/{scenario.Bia:D}?v={BiaPicture}", avatar = (string?)null, isMe = false }
        }, unit.GetProperty("people"));
        var week = await Get(ana, $"{Ranking}?scope=unit&period=week");
        AssertSame(Head(scope: "unit", period: "week"), week.GetProperty("head"));
        Assert.Equal((1, 2), (week.GetProperty("ranked").GetInt32(), week.GetProperty("participants").GetInt32()));
        var sector = await Get(ana, $"{Ranking}?scope=sector");
        AssertSame(new { position = 1, points = 100, stars = 3, games = 1, avatar = AnaLook, ahead = (object?)null }, sector.GetProperty("me"));
        Assert.Equal(1, sector.GetProperty("participants").GetInt32());

        // the units, and the sectors of their unit, by the points per person
        object Group(int position, string name, string? within, int members, int average, bool isMine) => new { position, name, within, members, players = members, average, isMine };
        AssertSame(new
        {
            head = Head(by: "unit"),
            ranked = 2,
            best = 80,
            myGroup = new { position = 2, name = "Norte", within = (string?)null, members = 2, players = 2, average = 75 },
            groups = new[] { Group(1, "Sul", null, 1, 80, false), Group(2, "Norte", null, 2, 75, true) }
        }, await Get(ana, $"{Ranking}?by=unit&scope=unit"));
        AssertSame(new
        {
            head = Head(by: "sector", scope: "unit"),
            ranked = 2,
            best = 100,
            myGroup = new { position = 1, name = "Solda", within = "Norte", members = 1, players = 1, average = 100 },
            groups = new[] { Group(1, "Solda", "Norte", 1, 100, true), Group(2, "Pintura", "Norte", 1, 50, false) }
        }, await Get(ana, $"{Ranking}?by=sector&scope=unit"));
        AssertSame(Head(), (await Get(ana, $"{Ranking}?by=planeta&scope=planeta&period=planeta")).GetProperty("head"));

        // who has no unit and no point still has a card, and only the first ones to see
        using var davi = await scenario.SignInAsync("davi");
        var his = await Get(davi, $"{Ranking}?scope=unit");
        AssertSame(new { position = (int?)null, points = 0, stars = 0, games = 0, avatar = (string?)null, ahead = (object?)null }, his.GetProperty("me"));
        Assert.Equal(Enumerable.Range(1, 10), Positions(his));
        Assert.Equal(("all", false, false),
            (his.GetProperty("head").GetProperty("scope").GetString(), his.GetProperty("head").GetProperty("canScopeUnit").GetBoolean(), his.GetProperty("head").GetProperty("canScopeSector").GetBoolean()));
    }

    [DockerFact]
    public async Task The_company_sees_everyone_and_how_each_game_went()
    {
        await using var scenario = await RankingScenario.StartAsync();
        await using var other = await scenario.Company.OtherCompanyAsync("outra", "Outra");
        var admin = scenario.Company;

        // a unit: its numbers, its people, its sectors; the place of a unit is among all of them
        AssertSame(new
        {
            participants = 2,
            players = 2,
            ranked = 2,
            games = 2,
            stars = 5,
            points = 150,
            found = 2,
            people = new[]
            {
                new { position = 1, id = scenario.Ana, name = "Ana Lima", unit = "Norte", sector = "Solda", games = 1, stars = 3, points = 100 },
                new { position = 2, id = scenario.Bia, name = "Bia Souza", unit = "Norte", sector = "Pintura", games = 1, stars = 2, points = 50 }
            },
            sectors = new[]
            {
                new { position = 1, unitId = scenario.North, sectorId = scenario.Welding, name = "Solda", within = "Norte", members = 1, players = 1, points = 100, average = 100 },
                new { position = 2, unitId = scenario.North, sectorId = scenario.Painting, name = "Pintura", within = "Norte", members = 1, players = 1, points = 50, average = 50 }
            },
            units = new[]
            {
                new { position = 1, unitId = scenario.South, sectorId = (Guid?)null, name = "Sul", within = (string?)null, members = 1, players = 1, points = 80, average = 80 },
                new { position = 2, unitId = scenario.North, sectorId = (Guid?)null, name = "Norte", within = (string?)null, members = 2, players = 2, points = 150, average = 75 }
            }
        }, await admin.Get($"{Company}?unitId={scenario.North}"));

        // a sector in every unit, who has no unit, a page of them, a name, and only this week
        Assert.Equal(["Ana Lima", "Caio Reis"], Names(await admin.Get($"{Company}?sectorId={scenario.Welding}")));
        Assert.Equal(["Colega 02"], Names(await admin.Get($"{Company}?unplaced=true&skip=8&take=1")));
        var found = await admin.Get($"{Company}?q=%20ANA%20");
        Assert.Equal((13, 1, 11), (found.GetProperty("players").GetInt32(), found.GetProperty("found").GetInt32(), found.GetProperty("people")[0].GetProperty("position").GetInt32()));
        Assert.Equal(12, (await admin.Get($"{Company}?period=week")).GetProperty("players").GetInt32());

        // each game, the one that does not count included, with the answers to its question
        object[] Question(int answered, int correct, int yes, int no) =>
            [new { index = 0, text = "Usar o capacete é obrigatório?", answered, correct, options = new[] { new { text = "Sim", count = yes, correct = true }, new { text = "Não", count = no, correct = false } } }];
        AssertSame(new object[]
        {
            new { id = scenario.Game, title = "Capacetes", gameType = "Quiz", countsForRanking = true, players = 2, averageStars = 2.5, averagePoints = 75, likes = 1, dislikes = 1, questions = Question(2, 1, 1, 1) },
            new { id = scenario.Loose, title = "Botas", gameType = "Quiz", countsForRanking = false, players = 1, averageStars = 3, averagePoints = 999, likes = 0, dislikes = 0, questions = Question(0, 0, 0, 0) }
        }, await admin.Get($"{Company}/games?unitId={scenario.North}"));
        Assert.Equal([14, 1], (await admin.Get($"{Company}/games")).EnumerateArray().Select(game => game.GetProperty("players").GetInt32()));
        AssertSame(new { id = scenario.Game, players = 14, averageStars = 2.9, likes = 1, dislikes = 1 },
            (await Get(scenario.Operation, $"{Catalog}/modules/metrics")).EnumerateArray().Single(game => Id(game) == scenario.Game));

        // and the operation opens who they are, in every company, and the trainings the game is in
        var everywhere = await Get(scenario.Operation, $"{Catalog}/modules/{scenario.Game}/people?sort=name");
        Assert.Equal((14, "Ana Lima"), (everywhere.GetProperty("totalCount").GetInt32(), everywhere.GetProperty("items")[0].GetProperty("person").GetString()));
        Assert.Equal(1, (await Get(scenario.Operation, $"{Catalog}/modules/{scenario.Game}/people?search=ana%20lima")).GetProperty("totalCount").GetInt32());
        var uses = (await Get(scenario.Operation, $"{Catalog}/modules")).EnumerateArray().Single(game => Id(game) == scenario.Game).GetProperty("usageCount").GetInt32();
        Assert.InRange((await Get(scenario.Operation, $"{Catalog}/modules/{scenario.Game}/trainings")).GetProperty("totalCount").GetInt32(), Math.Min(1, uses), uses);

        // another company has none of it
        Assert.Equal(0, (await other.Get(Company)).GetProperty("players").GetInt32());
        Assert.Empty((await other.Get($"{Company}/games")).EnumerateArray());
    }

    [DockerFact]
    public async Task The_company_decides_what_its_people_see_of_it()
    {
        await using var scenario = await RankingScenario.StartAsync();
        var admin = scenario.Company;
        using var ana = await scenario.SignInAsync("ana");
        using var inside = await admin.OperationAsync();
        inside.DefaultRequestHeaders.Add(PlatformCompanyContextMiddleware.HeaderName, admin.TenantId.ToString());
        AssertSame(new { visible = true, showGroups = true, firstNameOnly = false, prize = (string?)null }, await admin.Get($"{Company}/settings"));

        // only first names, no picture but their own, and no dispute between units
        await admin.Send(HttpMethod.Put, $"{Company}/settings", new { visible = true, showGroups = false, firstNameOnly = true, prize = "  Vale-presente " });
        var shown = await Get(ana, $"{Ranking}?by=unit&scope=unit");
        Assert.Equal(["Ana Lima", "Bia"], Names(shown));
        Assert.All(shown.GetProperty("people").EnumerateArray(), person => Assert.Equal(JsonValueKind.Null, person.GetProperty("picture").ValueKind));
        Assert.Equal(("people", false, "Vale-presente"),
            (shown.GetProperty("head").GetProperty("by").GetString(), shown.GetProperty("head").GetProperty("showGroups").GetBoolean(), shown.GetProperty("head").GetProperty("prize").GetString()));

        // closed, only who administrates the company and the operation still see it; the operation has no card there
        AssertSame(new { visible = false, showGroups = true, firstNameOnly = false, prize = (string?)null },
            await admin.Send(HttpMethod.Put, $"{Company}/settings", new { visible = false, showGroups = true, firstNameOnly = false, prize = " " }));
        AssertSame(new { visible = false }, await Get(ana, Ranking));
        Assert.Equal(13, (await admin.Get(Ranking)).GetProperty("ranked").GetInt32());
        var asOperation = await Get(inside, $"{Company}/as-participant?by=people&scope=unit&top=500");
        Assert.Equal((13, "all", JsonValueKind.Null),
            (asOperation.GetProperty("ranked").GetInt32(), asOperation.GetProperty("head").GetProperty("scope").GetString(), asOperation.GetProperty("me").ValueKind));

        // the company's numbers are not a participant's, and outside a company there is no ranking
        foreach (var path in new[] { "", "/games", "/settings", "/as-participant" }) Assert.Equal(HttpStatusCode.Forbidden, await StatusOf(ana, Company + path));
        foreach (var path in new[] { Ranking, Company, $"{Company}/games", $"{Company}/settings", $"{Company}/as-participant" })
            Assert.Equal(HttpStatusCode.Forbidden, await StatusOf(scenario.Operation, path));
    }

    private static IEnumerable<int> Positions(JsonElement ranking) =>
        ranking.GetProperty("people").EnumerateArray().Select(person => person.GetProperty("position").GetInt32());

    private static IEnumerable<string?> Names(JsonElement ranking) =>
        ranking.GetProperty("people").EnumerateArray().Select(person => person.GetProperty("name").GetString());
}
