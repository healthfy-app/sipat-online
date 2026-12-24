using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace SipatOnline.IntegrationTests.Support;

/// <summary>What is not of Vila Velha in the coordinator scenario: as it is kept, and what identifies it in an answer.</summary>
internal static class CoordinatorOtherUnit
{
    /// <summary>
    /// Everything that is not of Vila Velha, as it is kept: the same before and after whatever its coordinator tries.
    /// </summary>
    public static Task<string> OthersAsync(this CoordinatorScenario scenario) => scenario.QueryAsync(async db =>
    {
        Guid[] trainings = [scenario.Theirs, scenario.Draft, scenario.Everyones, scenario.Both];
        var courses = await db.SipatEvents.AsNoTracking().Where(item => trainings.Contains(item.Id)).OrderBy(item => item.Id).Select(item => item.CourseId).ToListAsync();
        return JsonSerializer.Serialize(new
        {
            people = await db.Users.AsNoTracking().Where(item => item.TenantId == CoordinatorScenario.Tenant && item.UnitId != scenario.VilaVelha).OrderBy(item => item.Id)
                .Select(item => new { item.Id, item.DisplayName, item.EmployeeIdentifier, item.RegistrationNumber, item.Email, item.Phone, item.UnitId, item.SectorId, item.IsActive, item.PasswordHash, item.SecurityStamp }).ToListAsync(),
            everyone = await db.Users.CountAsync(item => item.TenantId == CoordinatorScenario.Tenant),
            roles = await db.UserRoles.AsNoTracking().OrderBy(item => item.UserId).ThenBy(item => item.RoleId).ToListAsync(),
            coordinators = await db.UnitCoordinators.AsNoTracking().OrderBy(item => item.UserId).ThenBy(item => item.UnitId).ToListAsync(),
            units = await db.CompanyUnits.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.IsActive }).ToListAsync(),
            sectors = await db.CompanyUnitSectors.AsNoTracking().Where(item => item.UnitId != scenario.VilaVelha).OrderBy(item => item.UnitId).ThenBy(item => item.SectorId).Select(item => new { item.UnitId, item.SectorId }).ToListAsync(),
            trainings = await db.SipatEvents.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Title, item.Status, item.StartsAt, item.EndsAt, item.CourseId }).ToListAsync(),
            targets = await db.SipatEventTargets.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.SipatEventId, item.UnitId, item.SectorId }).ToListAsync(),
            videos = await db.PlatformCourseVideoLinks.AsNoTracking().Where(item => courses.Contains(item.CourseId)).OrderBy(item => item.CourseId).ThenBy(item => item.Position)
                .Select(item => new { item.CourseId, item.VideoId, item.TitleOverride }).ToListAsync(),
            contents = await db.PlatformCourses.AsNoTracking().Where(item => courses.Contains(item.Id)).OrderBy(item => item.Id).Select(item => new { item.Id, item.Title, item.Status }).ToListAsync(),
            games = await db.PlatformCourseModuleLinks.AsNoTracking().OrderBy(item => item.CourseId).ThenBy(item => item.Order).Select(item => new { item.CourseId, item.ModuleId }).ToListAsync(),
            modules = await db.GameModules.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Title }).ToListAsync(),
            days = await db.LearningTracks.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.SipatEventId, item.CurrentRevisionId }).ToListAsync(),
            requests = await db.SignupRequests.AsNoTracking().Where(item => item.UnitId != scenario.VilaVelha).OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.Status, item.UnitId, item.RegistrationNumber }).ToListAsync(),
            links = await db.SignupLinks.AsNoTracking().Where(item => item.UnitId != scenario.VilaVelha).OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.UnitId, item.IsOpen, item.KeyHash, item.Misses, item.Instant, item.Gate }).ToListAsync(),
            roster = await db.SignupRoster.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.Name, item.UnitId }).ToListAsync(),
            help = await db.HelpRequests.AsNoTracking().Where(item => item.RequesterId != scenario.Vera).OrderBy(item => item.Id).Select(item => new { item.Id, item.Status, item.LastAnswerId }).ToListAsync(),
            comments = await db.VideoComments.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.RemovedAt, item.HiddenAt, item.ParentId }).ToListAsync(),
            reports = await db.VideoCommentReports.AsNoTracking().OrderBy(item => item.Id).Select(item => new { item.Id, item.ResolvedAt }).ToListAsync(),
            muted = await db.ChatMutes.AsNoTracking().OrderBy(item => item.UserId).Select(item => item.UserId).ToListAsync(),
            pictures = await db.UserPictures.AsNoTracking().OrderBy(item => item.UserId).Select(item => item.UserId).ToListAsync(),
            certificates = await db.ParticipationCertificates.CountAsync()
        });
    });

    /// <summary>What identifies the other unit, its people and what is theirs: none of it comes in an answer.</summary>
    public static IReadOnlyList<string> HiddenIds(this CoordinatorScenario scenario) =>
    [
        .. new[] { scenario.Serra, scenario.SerraSector, scenario.Sergio, scenario.Selma, scenario.Unplaced, scenario.Theirs, scenario.Draft, scenario.Link, scenario.Request, scenario.RequestWithoutUnit, scenario.RosterLine, scenario.Certificate, scenario.ChatReport }.Select(id => id.ToString("D"))
    ];
}
