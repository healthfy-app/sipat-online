using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;
using SipatOnline.Infrastructure.Tenancy;
using SipatOnline.Learning.Application.Catalog;

namespace SipatOnline.Infrastructure.Learning;

/// <summary>What the company lets its participants see of the games ranking.</summary>
public sealed record RankingSettings(bool Visible, bool ShowGroups, bool FirstNameOnly, string? Prize);

/// <summary>One participant of the company with what they made in the games that count; <paramref name="Games"/> 0: has not played.</summary>
public sealed record RankingPlayer(Guid Id, string Name, Guid? UnitId, Guid? SectorId, int Points, int Stars, int Games, DateTimeOffset? Reached);

/// <summary>A person in a ranking, with the place they are in.</summary>
public sealed record RankedPlayer(int Position, RankingPlayer Player);

/// <summary>
/// A unit, or a sector of a unit, in a ranking: placed by the points per person, counting everyone in it, played or not.
/// A sector's name is one for the whole company, so the team that disputes is the sector inside its unit
/// (<paramref name="Within"/>: that unit's name); in a company with no units it is the sector alone.
/// </summary>
public sealed record RankedGroup(int Position, Guid? UnitId, Guid? SectorId, string Name, string? Within, int Members, int Players, int Points, int Average);

/// <summary>Every participant of one company in one period, already in order, with the names of its units and sectors.</summary>
public sealed record RankingBoard(IReadOnlyList<RankingPlayer> Players, IReadOnlyDictionary<Guid, string> Units,
    IReadOnlyDictionary<Guid, string> Sectors, IReadOnlyList<RankedPlayer> Ranked);

/// <summary>How one alternative of a question was chosen.</summary>
public sealed record QuestionOptionMetric(string Text, int Count, bool Correct);

/// <summary>One question of a game: how many answered it and how many got it right at the first try.</summary>
public sealed record QuestionMetric(int Index, string Text, int Answered, int Correct, IReadOnlyList<QuestionOptionMetric> Options);

/// <summary>How a game went for the company: who played, how well, whether they liked it, and each of its questions.</summary>
public sealed record GameMetric(Guid Id, string Title, string GameType, bool CountsForRanking, int Players, double AverageStars,
    int AveragePoints, int Likes, int Dislikes, IReadOnlyList<QuestionMetric> Questions);

/// <summary>How a game of the library goes in every company together.</summary>
public sealed record LibraryGameMetric(Guid Id, int Players, double AverageStars, int Likes, int Dislikes);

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
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);
    // one at a time per company and period: when thousands open the ranking together, one adds it up and the rest wait for it
    private static readonly ConcurrentDictionary<string, SemaphoreSlim> Gates = new();

    public static string Period(string? value) => value is Week or Today ? value : All;

    public async Task<RankingSettings> SettingsAsync(Guid tenantId, CancellationToken token) => (await StandingAsync(tenantId, token)).Settings;

    /// <summary>What the company lets its participants see, and whether its plan has games (without them there is no ranking).</summary>
    public async Task<(RankingSettings Settings, bool InPlan)> StandingAsync(Guid tenantId, CancellationToken token)
    {
        var row = await db.Tenants.AsNoTracking().Where(item => item.Id == tenantId)
            .Select(item => new { item.RankingHidden, item.RankingGroupsHidden, item.RankingFirstNameOnly, item.RankingPrize, item.Plan })
            .SingleAsync(token);
        return (new RankingSettings(!row.RankingHidden, !row.RankingGroupsHidden, row.RankingFirstNameOnly, row.RankingPrize),
            CompanyCapabilities.Of(row.Plan).Quizzes);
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

    public Task<RankingBoard> BoardAsync(Guid tenantId, string period, CancellationToken token) =>
        KeptAsync($"game-ranking:{tenantId:N}:{period}", () => LoadAsync(tenantId, period, token), token);

    /// <summary>
    /// The address of the picture of each of these people who has one. Asked for at each answer, only for who is listed:
    /// a picture taken down is out of the ranking at once, and the board kept for a few seconds stays small.
    /// </summary>
    public async Task<IReadOnlyDictionary<Guid, string>> PicturesAsync(Guid tenantId, IReadOnlyCollection<Guid> people, CancellationToken token) =>
        people.Count == 0 ? new Dictionary<Guid, string>()
            : (await db.UserPictures.AsNoTracking().Where(item => item.TenantId == tenantId && people.Contains(item.UserId))
                .Select(item => new { item.UserId, item.Version }).ToListAsync(token))
                .ToDictionary(item => item.UserId, item => UserPictureEntity.Link(item.UserId, item.Version));

    /// <summary>The character each of these people chose, for who chose one. A character says nothing of who the person is.</summary>
    public async Task<IReadOnlyDictionary<Guid, string>> AvatarsAsync(Guid tenantId, IReadOnlyCollection<Guid> people, CancellationToken token) =>
        people.Count == 0 ? new Dictionary<Guid, string>()
            : (await db.UserAvatars.AsNoTracking().Where(item => item.TenantId == tenantId && people.Contains(item.UserId))
                .Select(item => new { item.UserId, item.Look }).ToListAsync(token))
                .ToDictionary(item => item.UserId, item => item.Look);

    /// <summary>How each game went, for the people of a unit or a sector when one is given.</summary>
    public Task<IReadOnlyList<GameMetric>> GamesAsync(Guid tenantId, PeopleScope scope, Guid? sectorId, CancellationToken token) =>
        KeptAsync($"game-metrics:{tenantId:N}:{scope.Key}:{sectorId:N}", () => LoadGamesAsync(tenantId, scope, sectorId, token), token);

    /// <summary>Every game that was played, in all companies: who finished it, the stars and whether it was liked.</summary>
    public Task<IReadOnlyList<LibraryGameMetric>> LibraryAsync(CancellationToken token) =>
        KeptAsync("game-library-metrics", async () => (IReadOnlyList<LibraryGameMetric>)(await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.Outcome == "completed" && item.GameModuleId != null)
            .GroupBy(item => item.GameModuleId!.Value)
            .Select(group => new
            {
                Id = group.Key,
                Players = group.Select(item => item.ParticipantId).Distinct().Count(),
                Stars = group.Average(item => (double)item.Stars),
                Likes = group.Count(item => item.Liked == true),
                Dislikes = group.Count(item => item.Liked == false)
            })
            .ToListAsync(token))
            .Select(item => new LibraryGameMetric(item.Id, item.Players, Math.Round(item.Stars, 1), item.Likes, item.Dislikes)).ToArray(), token);

    private async Task<T> KeptAsync<T>(string key, Func<Task<T>> load, CancellationToken token) where T : class
    {
        if (cache.TryGetValue(key, out T? kept) && kept is not null) return kept;
        var gate = Gates.GetOrAdd(key, _ => new SemaphoreSlim(1, 1));
        await gate.WaitAsync(token);
        try
        {
            if (cache.TryGetValue(key, out kept) && kept is not null) return kept;
            var fresh = await load();
            cache.Set(key, fresh, Kept);
            return fresh;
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

    /// <summary>Who made points, in order: more points, then more stars, then who got there first. Without a point nobody is placed.</summary>
    public static IReadOnlyList<RankedPlayer> Rank(IEnumerable<RankingPlayer> players) =>
        players.Where(player => player.Points > 0)
            .OrderByDescending(player => player.Points).ThenByDescending(player => player.Stars)
            .ThenBy(player => player.Reached).ThenBy(player => player.Name, StringComparer.CurrentCultureIgnoreCase)
            .Select((player, index) => new RankedPlayer(index + 1, player)).ToArray();

    /// <summary>The units, by points per person; people without one are left out.</summary>
    public static IReadOnlyList<RankedGroup> RankUnits(IEnumerable<RankingPlayer> players, RankingBoard board) =>
        Place(players.Where(player => player.UnitId is Guid unit && board.Units.ContainsKey(unit))
            .GroupBy(player => player.UnitId!.Value)
            .Select(group => Group(group.Key, null, board.Units[group.Key], null, group)));

    /// <summary>The sectors, each inside its unit, by points per person; people without a sector are left out.</summary>
    public static IReadOnlyList<RankedGroup> RankSectors(IEnumerable<RankingPlayer> players, RankingBoard board) =>
        Place(players.Where(player => player.SectorId is Guid sector && board.Sectors.ContainsKey(sector))
            .GroupBy(player => (Unit: player.UnitId is Guid unit && board.Units.ContainsKey(unit) ? unit : (Guid?)null, Sector: player.SectorId!.Value))
            .Select(group => Group(group.Key.Unit, group.Key.Sector, board.Sectors[group.Key.Sector],
                group.Key.Unit is Guid unit ? board.Units[unit] : null, group)));

    private static RankedGroup Group(Guid? unitId, Guid? sectorId, string name, string? within, IEnumerable<RankingPlayer> people)
    {
        var members = people.ToArray();
        var points = members.Sum(player => player.Points);
        return new RankedGroup(0, unitId, sectorId, name, within, members.Length, members.Count(player => player.Games > 0), points,
            (int)Math.Round((double)points / members.Length));
    }

    private static IReadOnlyList<RankedGroup> Place(IEnumerable<RankedGroup> groups) =>
        groups.OrderByDescending(group => group.Average).ThenByDescending(group => group.Players)
            .ThenBy(group => group.Name, StringComparer.CurrentCultureIgnoreCase).ThenBy(group => group.Within, StringComparer.CurrentCultureIgnoreCase)
            .Select((group, index) => group with { Position = index + 1 }).ToArray();

    private async Task<IReadOnlyList<GameMetric>> LoadGamesAsync(Guid tenantId, PeopleScope scope, Guid? sectorId, CancellationToken token)
    {
        var everyone = scope.IsEveryone && sectorId == null;
        var within = db.Users.Where(user => user.TenantId == tenantId && (sectorId == null || user.SectorId == sectorId)).Within(scope).Select(user => user.Id);
        var played = await db.LearningActivityOutcomes.AsNoTracking()
            .Where(item => item.TenantId == tenantId && item.Outcome == "completed" && item.GameModuleId != null &&
                (everyone || within.Contains(item.ParticipantId)))
            .GroupBy(item => item.GameModuleId!.Value)
            .Select(group => new
            {
                Id = group.Key,
                Players = group.Select(item => item.ParticipantId).Distinct().Count(),
                Stars = group.Average(item => (double)item.Stars),
                Points = group.Average(item => (double)item.Score),
                Likes = group.Count(item => item.Liked == true),
                Dislikes = group.Count(item => item.Liked == false)
            })
            .ToListAsync(token);
        if (played.Count == 0) return [];
        var ids = played.Select(item => item.Id).ToArray();
        var answers = await db.GameQuestionAnswers.AsNoTracking()
            .Where(item => item.TenantId == tenantId && ids.Contains(item.GameModuleId) &&
                (everyone || within.Contains(item.ParticipantId)))
            .GroupBy(item => new { item.GameModuleId, item.QuestionIndex, item.Chosen, item.Correct })
            .Select(group => new { group.Key.GameModuleId, group.Key.QuestionIndex, group.Key.Chosen, group.Key.Correct, Count = group.Count() })
            .ToListAsync(token);
        var byGame = answers.ToLookup(item => item.GameModuleId);
        var games = await db.GameModules.AsNoTracking().Where(game => ids.Contains(game.Id)).ToDictionaryAsync(game => game.Id, token);

        var result = new List<GameMetric>();
        foreach (var item in played)
        {
            // a game that was deleted has no title or questions left to show
            if (!games.TryGetValue(item.Id, out var game)) continue;
            var type = (GamificationGameType)game.GameType;
            var asked = type is GamificationGameType.Quiz or GamificationGameType.Scenario
                ? (JsonSerializer.Deserialize<GameQuestion[]>(game.QuestionsJson, Json) ?? [])
                    .Select(question => (question.Text, Options: (IReadOnlyList<string>)question.Options, question.CorrectIndex)).ToArray()
                : type is GamificationGameType.SafeOrRisky && game.ContentJson is not null
                    ? (JsonSerializer.Deserialize<GameContent>(game.ContentJson, Json)?.Cards ?? [])
                        .Select(card => (card.Text, Options: (IReadOnlyList<string>)["Arriscado", "Seguro"], CorrectIndex: card.Safe ? 1 : 0)).ToArray()
                    : [];
            var questions = asked.Select((question, index) =>
            {
                var given = byGame[item.Id].Where(answer => answer.QuestionIndex == index).ToArray();
                return new QuestionMetric(index, question.Text, given.Sum(answer => answer.Count),
                    given.Where(answer => answer.Correct).Sum(answer => answer.Count),
                    question.Options.Select((option, place) => new QuestionOptionMetric(option,
                        given.Where(answer => answer.Chosen == place).Sum(answer => answer.Count), place == question.CorrectIndex)).ToArray());
            }).ToArray();
            result.Add(new GameMetric(item.Id, game.Title, type.ToString(), game.CountsForRanking, item.Players,
                Math.Round(item.Stars, 1), (int)Math.Round(item.Points), item.Likes, item.Dislikes, questions));
        }
        return result.OrderByDescending(game => game.Players).ThenBy(game => game.Title, StringComparer.CurrentCultureIgnoreCase).ToArray();
    }
}
