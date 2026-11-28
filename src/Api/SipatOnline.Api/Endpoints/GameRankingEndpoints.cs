using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Learning;

namespace SipatOnline.Api.Endpoints;

/// <summary>The games ranking: what a participant sees of it, and the whole of it for the company.</summary>
public static class GameRankingEndpoints
{
    private const int Top = 10;

    public static IEndpointRouteBuilder MapGameRankingEndpoints(this IEndpointRouteBuilder endpoints)
    {
        // by: people | sector | unit; scope: all | unit | sector (the participant's own); period: all | week | today
        endpoints.MapGet("/api/learning/ranking", async (string? by, string? scope, string? period, ITenantContext tenant,
            ICurrentActor actor, GameRankingService ranking, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } tenantId || !Guid.TryParse(actor.UserId, out var userId)) return Results.Forbid();
            var settings = await ranking.SettingsAsync(tenantId.Value, token);
            if (!settings.Visible) return Results.Ok(new { visible = false });
            var chosen = GameRankingService.Period(period);
            var board = await ranking.BoardAsync(tenantId.Value, chosen, token);
            var me = board.Players.FirstOrDefault(player => player.Id == userId);
            by = settings.ShowGroups && by is "sector" or "unit" ? by : "people";
            scope = scope is "unit" && me?.UnitId is not null ? "unit"
                : scope is "sector" && me?.SectorId is not null && by == "people" ? "sector" : "all";
            var within = board.Players.Where(player =>
                scope == "all" || (scope == "unit" ? player.UnitId == me!.UnitId : player.SectorId == me!.SectorId)).ToArray();
            string? Unit(Guid? id) => id is Guid value ? board.Units.GetValueOrDefault(value) : null;
            string? Sector(Guid? id) => id is Guid value ? board.Sectors.GetValueOrDefault(value) : null;
            string Shown(RankingPlayer player) => settings.FirstNameOnly && player.Id != userId
                ? player.Name.Split(' ', StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? player.Name : player.Name;
            var head = new { visible = true, settings.ShowGroups, settings.Prize, by, scope, period = chosen,
                myUnit = Unit(me?.UnitId), mySector = Sector(me?.SectorId) };

            if (by != "people")
            {
                var groups = by == "unit"
                    ? GameRankingService.RankGroups(board.Players, player => player.UnitId, board.Units)
                    : GameRankingService.RankGroups(within, player => player.SectorId, board.Sectors);
                var mine = by == "unit" ? me?.UnitId : me?.SectorId;
                return Results.Ok(new
                {
                    head,
                    groups = groups.Select(group => new
                    {
                        group.Position, group.Name, group.Members, group.Players, group.Average, isMine = group.Id == mine
                    })
                });
            }

            // the whole company is already in order; a part of it is put in order here
            var ranked = scope == "all" ? board.Ranked : GameRankingService.Rank(within);
            var place = ranked.FirstOrDefault(item => item.Player.Id == userId);
            // the first ones, and the participant with the two around them when further down
            var shown = ranked.Take(Top).ToList();
            if (place is not null && place.Position > Top)
                shown.AddRange(ranked.Skip(Math.Max(Top, place.Position - 2)).Take(place.Position - Math.Max(Top, place.Position - 2) + 1));
            var ahead = place is { Position: > 1 } ? ranked[place.Position - 2] : null;
            return Results.Ok(new
            {
                head,
                ranked = ranked.Count,
                me = place is null ? null : new
                {
                    place.Position, place.Player.Points, place.Player.Stars, place.Player.Games,
                    ahead = ahead is null ? null : new { name = Shown(ahead.Player), points = ahead.Player.Points }
                },
                people = shown.Select(item => new
                {
                    item.Position, name = Shown(item.Player), unit = Unit(item.Player.UnitId), sector = Sector(item.Player.SectorId),
                    item.Player.Points, isMe = item.Player.Id == userId
                })
            });
        }).RequireAuthorization("ParticipateInLearning").WithTags("Game ranking");

        var admin = endpoints.MapGroup("/api/admin/learning/ranking").WithTags("Game ranking");
        // the people come a page at a time (skip, take) and can be searched by name (q): a company can have thousands
        admin.MapGet("", async (Guid? unitId, Guid? sectorId, string? period, string? q, int? skip, int? take, ITenantContext tenant,
            GameRankingService ranking, CancellationToken token) =>
        {
            if (tenant.CurrentTenantId is not { } tenantId) return Results.Forbid();
            var board = await ranking.BoardAsync(tenantId.Value, GameRankingService.Period(period), token);
            var within = board.Players.Where(player => (unitId == null || player.UnitId == unitId) &&
                (sectorId == null || player.SectorId == sectorId)).ToArray();
            var ranked = unitId == null && sectorId == null ? board.Ranked : GameRankingService.Rank(within);
            var search = q?.Trim();
            var found = string.IsNullOrEmpty(search) ? ranked
                : ranked.Where(item => item.Player.Name.Contains(search, StringComparison.CurrentCultureIgnoreCase)).ToArray();
            object Groups(IReadOnlyList<RankedGroup> groups) => groups.Select(group => new
            {
                group.Position, group.Id, group.Name, group.Members, group.Players, group.Points, group.Average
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
                    item.Position, item.Player.Id, item.Player.Name,
                    unit = item.Player.UnitId is Guid unit ? board.Units.GetValueOrDefault(unit) : null,
                    sector = item.Player.SectorId is Guid sector ? board.Sectors.GetValueOrDefault(sector) : null,
                    item.Player.Games, item.Player.Stars, item.Player.Points
                }),
                // a sector's place among the sectors of the chosen unit; a unit's place among all of them
                sectors = Groups(GameRankingService.RankGroups(
                    board.Players.Where(player => unitId == null || player.UnitId == unitId), player => player.SectorId, board.Sectors)),
                units = Groups(GameRankingService.RankGroups(board.Players, player => player.UnitId, board.Units))
            });
        }).RequireAuthorization("ViewTenantLearning");

        admin.MapGet("/settings", async (ITenantContext tenant, GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId ? Results.Ok(await ranking.SettingsAsync(tenantId.Value, token)) : Results.Forbid())
            .RequireAuthorization("ViewTenantLearning");

        admin.MapPut("/settings", async (RankingSettings request, ITenantContext tenant, GameRankingService ranking, CancellationToken token) =>
            tenant.CurrentTenantId is { } tenantId ? Results.Ok(await ranking.SaveSettingsAsync(tenantId.Value, request, token)) : Results.Forbid())
            .RequireAuthorization("ManageTenantSipats");

        return endpoints;
    }
}
