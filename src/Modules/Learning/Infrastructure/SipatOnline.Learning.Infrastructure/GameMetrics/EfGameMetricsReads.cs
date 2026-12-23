using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Application.Activities;
using SipatOnline.Learning.Application.GameMetrics;
using SipatOnline.Learning.Infrastructure.Games;

namespace SipatOnline.Learning.Infrastructure.GameMetrics;

/// <summary>What was made in each game, added up by the database.</summary>
public sealed class EfGameMetricsReads(PlatformDbContext db) : IGameMetricsReads
{
    public async Task<IReadOnlyList<PlayedGame>> OfCompanyAsync(Guid companyId, PeopleScope scope, Guid? sectorId, CancellationToken cancellationToken)
    {
        var everyone = scope.IsEveryone && sectorId == null;
        var within = db.Users.OfCompany(companyId).Where(user => sectorId == null || user.SectorId == sectorId).Within(scope).Select(user => user.Id);
        var played = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(companyId).Where(item => item.Outcome == ActivityOutcomes.Completed && item.GameModuleId != null &&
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
            .ToListAsync(cancellationToken);
        if (played.Count == 0) return [];

        var ids = played.Select(item => item.Id).ToArray();
        var answers = (await db.GameQuestionAnswers.AsNoTracking()
            .OfCompany(companyId).Where(item => ids.Contains(item.GameModuleId) && (everyone || within.Contains(item.ParticipantId)))
            .GroupBy(item => new { item.GameModuleId, item.QuestionIndex, item.Chosen, item.Correct })
            .Select(group => new { group.Key.GameModuleId, group.Key.QuestionIndex, group.Key.Chosen, group.Key.Correct, Count = group.Count() })
            .ToListAsync(cancellationToken))
            .ToLookup(item => item.GameModuleId, item => new GivenAnswer(item.QuestionIndex, item.Chosen, item.Correct, item.Count));
        var games = await db.GameModules.AsNoTracking().Where(game => ids.Contains(game.Id)).ToDictionaryAsync(game => game.Id, cancellationToken);
        return [.. played.Where(item => games.ContainsKey(item.Id)).Select(item => new PlayedGame(
            games[item.Id].ToDomain(), item.Players, item.Stars, item.Points, item.Likes, item.Dislikes, [.. answers[item.Id]]))];
    }

    public async Task<IReadOnlyList<LibraryGameMetric>> OfLibraryAsync(CancellationToken cancellationToken) =>
        await db.LearningActivityOutcomes.AsNoTracking().AcrossCompanies()
            .Where(item => item.Outcome == ActivityOutcomes.Completed && item.GameModuleId != null)
            .GroupBy(item => item.GameModuleId!.Value)
            .Select(group => new LibraryGameMetric(
                group.Key,
                group.Select(item => item.ParticipantId).Distinct().Count(),
                group.Average(item => (double)item.Stars),
                group.Count(item => item.Liked == true),
                group.Count(item => item.Liked == false)))
            .ToListAsync(cancellationToken);
}
