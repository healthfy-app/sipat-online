using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence.Identity;
using SipatOnline.Learning.Domain.Activities;

namespace SipatOnline.Learning.Infrastructure.GameMetrics;

/// <summary>The games finished in a company: how many played one and who they are come from the same rows.</summary>
internal static class FinishedGames
{
    public static IQueryable<LearningActivityOutcomeEntity> FinishedGamesOf(this PlatformDbContext db, Guid companyId, PeopleScope scope, Guid? sectorId)
    {
        var (everyone, within) = (scope.IsEveryone && sectorId == null, db.PeopleOf(companyId, scope, sectorId));
        return db.LearningActivityOutcomes.OfCompany(companyId).Finished().Where(item => everyone || within.Contains(item.ParticipantId));
    }

    public static IQueryable<LearningActivityOutcomeEntity> Finished(this IQueryable<LearningActivityOutcomeEntity> outcomes) =>
        outcomes.Where(item => item.Outcome == ActivityOutcomes.Completed && item.GameModuleId != null);

    /// <summary>The people of these units and of this sector (none: of any), by their ids.</summary>
    public static IQueryable<Guid> PeopleOf(this PlatformDbContext db, Guid companyId, PeopleScope scope, Guid? sectorId) =>
        db.Users.OfCompany(companyId).Where(user => sectorId == null || user.SectorId == sectorId).Within(scope).Select(user => user.Id);
}
