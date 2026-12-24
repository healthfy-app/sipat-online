using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Learning;
using SipatOnline.Learning.Application.Ranking;

namespace SipatOnline.Api.Endpoints;

/// <summary>The games ranking: what a participant sees of it, and the whole of it for the company.</summary>
public static class GameRankingEndpoints
{
    private const int Top = 10;
    /// <summary>The most a participant can open of the list, by tapping the dots: it stays light for thousands of people.</summary>
    private const int MostShown = 500;

    public static IEndpointRouteBuilder MapGameRankingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // by: people | sector | unit; scope: all | unit | sector (the participant's own); period: all | week | today;
        // top: how many of the first ones are shown (the participant opens more by tapping the dots); 0 is only their own card
        endpoints.MapGet("/api/learning/ranking", async (string? by, string? scope, string? period, int? top, ITenantContext tenant,
            ICurrentActor actor, ICompanyReach reach, GameRankingService ranking, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } tenantId || !Guid.TryParse(actor.UserId, out var userId)) return Results.Forbid();
            return await AsParticipantAsync(by, scope, period, top, tenantId.Value, userId,
                async () => (await reach.CurrentAsync(token)).WholeCompany, ranking, token);
        }).RequireAuthorization().WithTags("Game ranking");

        // the operation's library: how each game goes in every company together
        endpoints.MapGet("/api/platform/catalog/modules/metrics", async (GameRankingService ranking, CancellationToken token) =>
            Results.Ok(await ranking.LibraryAsync(token)))
            .RequireAuthorization("ManagePlatform").WithTags("Game ranking");

        var admin = endpoints.MapGroup("/api/admin/learning/ranking").RequirePlan(PlanFeature.Games).WithTags("Game ranking");
        // the operation, entered in a company as its administrator, sees the ranking as the company's people see it: no
        // card of its own (it plays in no company), and even while the ranking is closed to them
        admin.MapGet("/as-participant", async (string? by, string? scope, string? period, int? top, ITenantContext tenant,
            GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId
                ? await AsParticipantAsync(by, scope, period, top, tenantId.Value, Guid.Empty, () => Task.FromResult(true), ranking, token)
                : Results.Forbid())
            .RequireAuthorization("ManageCompany");

        // the people come a page at a time (skip, take) and can be searched by name (q): a company can have thousands
        admin.MapGet("", async (Guid? unitId, bool? unplaced, Guid? sectorId, string? period, string? q, int? skip, int? take, ITenantContext tenant,
            GameRankingService ranking, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } tenantId) return Results.Forbid();
            var board = await ranking.BoardAsync(tenantId.Value, RankingPeriod.Of(period), token);
            var scope = PeopleScope.Asked(unitId, unplaced);
            var within = board.Players.Where(player => scope.Includes(player.UnitId) &&
                (sectorId == null || player.SectorId == sectorId)).ToArray();
            var ranked = scope.IsEveryone && sectorId == null ? board.Ranked : RankingOrder.Rank(within);
            var search = q?.Trim();
            var found = string.IsNullOrEmpty(search) ? ranked
                : ranked.Where(item => item.Player.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToArray();
            object Groups(IReadOnlyList<RankedGroup> groups) => groups.Select(group => new
            {
                group.Position,
                group.UnitId,
                group.SectorId,
                group.Name,
                group.Within,
                group.Members,
                group.Players,
                group.Points,
                group.Average
            });
            return Results.Ok(new
            {
                participants = within.Length,
                players = ranked.Count,
                games = ranked.Sum(item => item.Player.Games),
                stars = ranked.Sum(item => item.Player.Stars),
                points = ranked.Sum(item => item.Player.Points),
                found = found.Count,
                people = found.Skip(Math.Max(0, skip ?? 0)).Take(Math.Clamp(take ?? 50, 1, 200)).Select(item => new
                {
                    item.Position,
                    item.Player.Id,
                    item.Player.Name,
                    unit = item.Player.UnitId is Guid unit ? board.Units.GetValueOrDefault(unit) : null,
                    sector = item.Player.SectorId is Guid sector ? board.Sectors.GetValueOrDefault(sector) : null,
                    item.Player.Games,
                    item.Player.Stars,
                    item.Player.Points
                }),
                // the sectors of the chosen unit (or every sector, each inside its unit); a unit's place is among all of them
                sectors = Groups(RankingOrder.RankSectors(board.Players.Where(player => scope.Includes(player.UnitId)), board)),
                units = Groups(RankingOrder.RankUnits(board.Players, board))
            });
        }).RequireAuthorization("ManageCompany");

        // how each game went: who played, the stars, whether they liked it, and every question with its right answers
        admin.MapGet("/games", async (Guid? unitId, bool? unplaced, Guid? sectorId, ITenantContext tenant, GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId ? Results.Ok(await ranking.GamesAsync(tenantId.Value, PeopleScope.Asked(unitId, unplaced), sectorId, token)) : Results.Forbid())
            .RequireAuthorization("ManageCompany");

        admin.MapGet("/settings", async (ITenantContext tenant, GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId ? Results.Ok(await ranking.SettingsAsync(tenantId.Value, token)) : Results.Forbid())
            .RequireAuthorization("ManageCompany");

        admin.MapPut("/settings", async (RankingSettings request, ITenantContext tenant, GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId ? Results.Ok(await ranking.SaveSettingsAsync(tenantId.Value, request, token)) : Results.Forbid())
            .RequireAuthorization("ManageCompany");

        return endpoints;
    }

    /// <summary>
    /// The ranking as one person of the company sees it (by people, sector or unit; the whole company, their unit or
    /// their sector; ever, this week or today), with their own card. A <paramref name="userId"/> that is nobody's
    /// gives no card, and "my unit" and "my sector" become the whole company.
    /// </summary>
    private static async Task<IResult> AsParticipantAsync(string? by, string? scope, string? period, int? top, Guid tenantId, Guid userId,
        Func<Task<bool>> manages, GameRankingService ranking, CancellationToken token)
    {
        var (settings, inPlan) = await ranking.StandingAsync(tenantId, token);
        // a plan without games has no ranking, for anyone
        if (!inPlan) return Results.Ok(new { visible = false });
        // who administrates the whole company sees the ranking even while it is closed to the participants
        if (!settings.Visible && !await manages()) return Results.Ok(new { visible = false });
        var chosen = RankingPeriod.Of(period);
        var board = await ranking.BoardAsync(tenantId, chosen, token);
        var me = board.Players.FirstOrDefault(player => player.Id == userId);
        by = settings.ShowGroups && by is "sector" or "unit" ? by : "people";
        // "my sector" is the sector inside my unit: the people I work with
        scope = by == "unit" ? "all"
            : scope is "unit" && me?.UnitId is not null ? "unit"
            : scope is "sector" && me?.SectorId is not null && by == "people" ? "sector" : "all";
        var within = board.Players.Where(player => scope == "all" || (player.UnitId == me!.UnitId &&
            (scope == "unit" || player.SectorId == me.SectorId))).ToArray();
        string? Unit(Guid? id) => id is Guid value ? board.Units.GetValueOrDefault(value) : null;
        string? Sector(Guid? id) => id is Guid value ? board.Sectors.GetValueOrDefault(value) : null;
        string Shown(RankingPlayer player) => settings.FirstNameOnly && player.Id != userId
            ? player.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? player.Name : player.Name;
        var first = Math.Clamp(top ?? Top, Top, MostShown);
        var head = new
        {
            visible = true,
            settings.ShowGroups,
            settings.Prize,
            by,
            scope,
            period = chosen,
            myUnit = Unit(me?.UnitId),
            mySector = Sector(me?.SectorId),
            // the choices this person has: nobody without a unit can ask for "my unit"
            canScopeUnit = me?.UnitId is not null && board.Units.Count > 1,
            canScopeSector = me?.SectorId is not null,
            hasUnits = board.Units.Count > 1,
            hasSectors = board.Sectors.Count > 0
        };

        if (by != "people")
        {
            var groups = by == "unit" ? RankingOrder.RankUnits(board.Players, board) : RankingOrder.RankSectors(within, board);
            bool Mine(RankedGroup group) => me is not null && (by == "unit" ? group.UnitId == me.UnitId
                : group.SectorId == me.SectorId && group.UnitId == (me.UnitId is Guid unit && board.Units.ContainsKey(unit) ? unit : (Guid?)null));
            var mine = groups.FirstOrDefault(Mine);
            var listed = Around(groups, mine?.Position, first);
            return Results.Ok(new
            {
                head,
                ranked = groups.Count,
                best = groups.Count > 0 ? groups[0].Average : 0,
                myGroup = mine is null ? null : new { mine.Position, mine.Name, mine.Within, mine.Members, mine.Players, mine.Average },
                groups = listed.Select(group => new
                {
                    group.Position,
                    group.Name,
                    group.Within,
                    group.Members,
                    group.Players,
                    group.Average,
                    isMine = Mine(group)
                })
            });
        }

        // the whole company is already in order; a part of it is put in order here
        var ranked = scope == "all" ? board.Ranked : RankingOrder.Rank(within);
        var place = ranked.FirstOrDefault(item => item.Player.Id == userId);
        var ahead = place is { Position: > 1 } ? ranked[place.Position - 2] : null;
        var shown = top == 0 ? [] : Around(ranked, place?.Position, first).ToArray();
        // where the company shows only first names, a face would say the rest: each one sees only their own
        var pictures = await ranking.PicturesAsync(tenantId, shown.Select(item => item.Player.Id)
            .Where(id => !settings.FirstNameOnly || id == userId).ToArray(), token);
        // the characters shown: the participant's own, beside the ranking, and the three of the podium
        var avatars = await ranking.AvatarsAsync(tenantId, shown.Where(item => item.Position <= 3).Select(item => item.Player.Id).Append(userId).Distinct().ToArray(), token);
        return Results.Ok(new
        {
            head,
            ranked = ranked.Count,
            participants = within.Length,
            // a participant always sees their own card; without a point it has no position and is not in the list
            me = me is null ? null : new
            {
                position = place?.Position,
                me.Points,
                me.Stars,
                me.Games,
                avatar = avatars.GetValueOrDefault(userId),
                ahead = ahead is null ? null : new { name = Shown(ahead.Player), points = ahead.Player.Points }
            },
            people = shown.Select(item => new
            {
                item.Position,
                name = Shown(item.Player),
                unit = Unit(item.Player.UnitId),
                sector = Sector(item.Player.SectorId),
                item.Player.Points,
                item.Player.Stars,
                picture = pictures.GetValueOrDefault(item.Player.Id),
                avatar = item.Position <= 3 ? avatars.GetValueOrDefault(item.Player.Id) : null,
                isMe = item.Player.Id == userId
            })
        });
    }

    /// <summary>The first ones of a list in order and, when the one asked for is further down, that one with its two neighbours.</summary>
    private static IEnumerable<T> Around<T>(IReadOnlyList<T> ordered, int? position, int first)
    {
        var shown = ordered.Take(first);
        if (position is not int place || place <= first) return shown;
        var from = Math.Max(first, place - 2);
        return shown.Concat(ordered.Skip(from).Take(place - from + 1));
    }
}
