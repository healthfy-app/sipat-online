using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>What the company lets its participants see of the games ranking.</summary>
public sealed record RankingSettings(bool Visible, bool ShowGroups, bool FirstNameOnly, string? Prize);

/// <summary>One participant of the company with what they made in the games that count; <paramref name="Games"/> 0: has not played.</summary>
public sealed record RankingPlayer(Guid Id, string Name, Guid? UnitId, Guid? SectorId, int Points, int Stars, int Games, DateTimeOffset? Reached);

/// <summary>A person in a ranking, with the place they are in.</summary>
public sealed record RankedPlayer(int Position, RankingPlayer Player);

/// <summary>A unit or a sector in a ranking: placed by the points per person, counting everyone in it, played or not.</summary>
public sealed record RankedGroup(int Position, Guid Id, string Name, int Members, int Players, int Points, int Average);

/// <summary>Every participant of one company in one period, with the names of its units and sectors.</summary>
public sealed record RankingBoard(IReadOnlyList<RankingPlayer> Players, IReadOnlyDictionary<Guid, string> Units,
    IReadOnlyDictionary<Guid, string> Sectors, IReadOnlyList<RankedPlayer> Ranked);

/// <summary>
/// The games ranking of a company. Only the games marked as counting enter it, wherever they are in the training; each
/// game enters with the participant's best points. The whole company is added up at once and kept for a few seconds,
/// since everyone opens the ranking in the same week.
/// </summary>
public sealed class GameRankingService(PlatformDbContext db, IMemoryCache cache, TimeProvider clock)
{
    public const string All = "all", Week = "week", Today = "today";
    private static readonly TimeSpan Kept = TimeSpan.FromSeconds(20);
    // the company's day turns at Brasília's midnight
    private static readonly TimeSpan Brasilia = TimeSpan.FromHours(-3);

    public static string Period(string? value) => value is Week or Today ? value : All;

    public async Task<RankingSettings> SettingsAsync(Guid tenantId, CancellationToken token)
    {
        var row = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.RankingHidden, item.RankingGroupsHidden, item.RankingFirstNameOnly, item.RankingPrize })
            .SingleAsync(token);
        return new RankingSettings(!row.RankingHidden, !row.RankingGroupsHidden, row.RankingFirstNameOnly, row.RankingPrize);
    }

    public async Task<RankingSettings> SaveSettingsAsync(Guid tenantId, RankingSettings settings, CancellationToken token)
    {
        var tenant = await db.Tenants.SingleAsync(item => item.Id == tenantId, token);
        var prize = settings.Prize?.Trim();
        tenant.RankingHidden = !settings.Visible;
        tenant.RankingGroupsHidden = !settings.ShowGroups;
        tenant.RankingFirstNameOnly = settings.FirstNameOnly;
        tenant.RankingPrize = string.IsNullOrEmpty(prize) ? null : prize.Length > 200 ? prize[..200] : prize;
        await db.SaveChangesAsync(token);
        return await SettingsAsync(tenantId, token);
    }

    // one at a time per company and period: when thousands open the ranking together, one adds it up and the rest wait for it
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, SemaphoreSlim> Gates = new();

    public async Task<RankingBoard> BoardAsync(Guid tenantId, string period, CancellationToken token)
    {
        var key = $"game-ranking:{tenantId:N}:{period}";
        if (cache.TryGetValue(key, out RankingBoard? kept) && kept is not null) return kept;
        var gate = Gates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(token);
        try
        {
            if (cache.TryGetValue(key, out kept) && kept is not null) return kept;
            var board = await LoadAsync(tenantId, period, token);
            cache.Set(key, board, Kept);
            return board;
        }
        finally
        {
            gate.Release();
        }
    }

    private async Task<RankingBoard> LoadAsync(Guid tenantId, string period, CancellationToken token)
    {
        var now = clock.GetUtcNow();
        DateTimeOffset? since = period switch
        {
            Today => new DateTimeOffset(now.ToOffset(Brasilia).Date, Brasilia).ToUniversalTime(),
            Week => now.AddDays(-7),
            _ => null
        };
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        var people = await db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenantId && user.IsActive && db.UserRoles.Any(link => link.UserId == user.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant)))
            .Select(user => new { user.Id, user.DisplayName, user.UnitId, user.SectorId })
            .ToListAsync(token);
        // a game counts while it is marked, and only in the training as it is now: a republished training starts over,
        // as its games do for the participant
        var made = await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.Outcome == "completed" && (since == null || item.RecordedAt >= since) &&
                db.GameModules.Any(game => game.Id == item.GameModuleId && game.CountsForRanking) &&
                db.LearningTracks.Any(track => track.TenantId == tenantId && track.CurrentRevisionId == item.RevisionId))
            .GroupBy(item => item.ParticipantId)
            .Select(group => new
            {
                Id = group.Key,
                Points = group.Sum(item => item.Score),
                Stars = group.Sum(item => item.Stars),
                Games = group.Count(),
                Reached = group.Max(item => item.RecordedAt)
            })
            .ToDictionaryAsync(item => item.Id, token);
        var units = await db.CompanyUnits.AsNoTracking().Where(item => item.TenantId == tenantId)
            .ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var sectors = await db.CompanySectors.AsNoTracking().Where(item => item.TenantId == tenantId)
            .ToDictionaryAsync(item => item.Id, item => item.Name, token);
        var players = people.Select(person => made.TryGetValue(person.Id, out var score)
            ? new RankingPlayer(person.Id, person.DisplayName, person.UnitId, person.SectorId, score.Points, score.Stars, score.Games, score.Reached)
            : new RankingPlayer(person.Id, person.DisplayName, person.UnitId, person.SectorId, 0, 0, 0, null)).ToArray();
        return new RankingBoard(players, units, sectors, Rank(players));
    }

    /// <summary>Who played, in order: more points, then more stars, then who got there first.</summary>
    public static IReadOnlyList<RankedPlayer> Rank(IEnumerable<RankingPlayer> players) =>
        players.Where(player => player.Games > 0)
            .OrderByDescending(player => player.Points).ThenByDescending(player => player.Stars)
            .ThenBy(player => player.Reached).ThenBy(player => player.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select((player, index) => new RankedPlayer(index + 1, player)).ToArray();

    /// <summary>The units or the sectors, by points per person; people without one are left out.</summary>
    public static IReadOnlyList<RankedGroup> RankGroups(IEnumerable<RankingPlayer> players, Func<RankingPlayer, Guid?> key,
        IReadOnlyDictionary<Guid, string> names) =>
        players.Where(player => key(player) is Guid id && names.ContainsKey(id))
            .GroupBy(player => key(player)!.Value)
            .Select(group => new
            {
                Id = group.Key,
                Members = group.Count(),
                Players = group.Count(player => player.Games > 0),
                Points = group.Sum(player => player.Points)
            })
            .Select(group => new { group, Average = (int)Math.Round((double)group.Points / group.Members) })
            .OrderByDescending(item => item.Average).ThenByDescending(item => item.group.Players).ThenBy(item => names[item.group.Id])
            .Select((item, index) => new RankedGroup(index + 1, item.group.Id, names[item.group.Id], item.group.Members,
                item.group.Players, item.group.Points, item.Average))
            .ToArray();
}
