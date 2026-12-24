using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Learning.Application.Ranking;
using SipatOnline.Learning.Domain.Activities;
using SipatOnline.Learning.Domain.Ranking;

namespace SipatOnline.Learning.Infrastructure.Ranking;

/// <summary>The board of a company, added up from what its participants made in the games that count.</summary>
public sealed class EfRankingBoards(PlatformDbContext db, TimeProvider clock) : IRankingBoards
{
    public async Task<RankingBoard> GetAsync(Guid companyId, string period, CancellationToken cancellationToken)
    {
        var since = RankingPeriod.Since(period, clock.GetUtcNow());
        var participant = PlatformRoles.Participant.ToUpperInvariant();
        var people = await db.Users.AsNoTracking()
            .OfCompany(companyId).Where(user => user.IsActive && db.UserRoles.Any(link => link.UserId == user.Id &&
                db.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == participant)))
            .Select(user => new { user.Id, user.DisplayName, user.UnitId, user.SectorId })
            .ToListAsync(cancellationToken);
        // a game counts while it is marked, and only in the training as it is now: a republished training starts over,
        // as its games do for the participant
        var made = await db.LearningActivityOutcomes.AsNoTracking()
            .OfCompany(companyId).Where(item => item.Outcome == ActivityOutcomes.Completed && (since == null || item.RecordedAt >= since) &&
                db.GameModules.Any(game => game.Id == item.GameModuleId && game.CountsForRanking) &&
                db.LearningTracks.Any(track => track.TenantId == companyId && track.CurrentRevisionId == item.RevisionId))
            .GroupBy(item => item.ParticipantId)
            .Select(group => new
            {
                Id = group.Key,
                Points = group.Sum(item => item.Score),
                Stars = group.Sum(item => item.Stars),
                Games = group.Count(),
                Reached = group.Max(item => item.RecordedAt)
            })
            .ToDictionaryAsync(item => item.Id, cancellationToken);
        var units = await db.CompanyUnits.AsNoTracking().OfCompany(companyId)
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        var sectors = await db.CompanySectors.AsNoTracking().OfCompany(companyId)
            .ToDictionaryAsync(item => item.Id, item => item.Name, cancellationToken);
        return RankingBoard.Of([.. people.Select(person => made.TryGetValue(person.Id, out var score)
            ? new RankingPlayer(person.Id, person.DisplayName, person.UnitId, person.SectorId, score.Points, score.Stars, score.Games, score.Reached)
            : new RankingPlayer(person.Id, person.DisplayName, person.UnitId, person.SectorId, 0, 0, 0, null))], units, sectors);
    }
}
