using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Team;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Chat;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Profile;

namespace SipatOnline.Identity.Infrastructure.Queries;

/// <summary>The team of a company: the administrators, each unit with its coordinators and people, and the latest levels given and taken.</summary>
public sealed class EfCompanyTeamQueries(PlatformDbContext db) : ICompanyTeamQueries
{
    private const int HistoryLength = 100;

    private static readonly string[] Recorded =
    [
        UserAuditActions.CoordinationGiven,
        UserAuditActions.CoordinationRemoved,
        UserAuditActions.LevelGiven,
        UserAuditActions.AdministratorRemoved
    ];

    public async Task<CompanyTeam> TeamAsync(TenantId tenantId, CancellationToken cancellationToken)
    {
        var tenant = tenantId.Value;
        var units = await db.CompanyUnits.AsNoTracking().Where(unit => unit.TenantId == tenant).OrderBy(unit => unit.Name)
            .Select(unit => new { unit.Id, unit.Name, unit.IsActive }).ToListAsync(cancellationToken);
        var names = units.ToDictionary(unit => unit.Id, unit => unit.Name);
        var counts = await db.People(tenant).AsNoTracking().Where(user => user.IsActive && user.UnitId != null)
            .GroupBy(user => user.UnitId!.Value).Select(group => new { group.Key, Count = group.Count() })
            .ToDictionaryAsync(item => item.Key, item => item.Count, cancellationToken);
        var links = await db.UnitCoordinators.AsNoTracking().Where(item => item.TenantId == tenant)
            .Select(item => new { item.UserId, item.UnitId }).ToListAsync(cancellationToken);
        var coordinating = links.Select(link => link.UserId).Distinct().ToArray();
        var administrators = await db.Users.AsNoTracking().Where(user => user.TenantId == tenant).OnlyAdministrators(db)
            .Select(user => user.Id).ToListAsync(cancellationToken);
        var members = (await db.Users.AsNoTracking()
            .Where(user => user.TenantId == tenant && (coordinating.Contains(user.Id) || administrators.Contains(user.Id)))
            .Select(user => new
            {
                user.Id,
                user.DisplayName,
                user.EmployeeIdentifier,
                user.IsActive,
                user.UnitId,
                Picture = db.UserPictures.Where(picture => picture.UserId == user.Id).Select(picture => picture.Version).FirstOrDefault()
            }).ToListAsync(cancellationToken)).ToDictionary(user => user.Id, user => new TeamMember(
                user.Id,
                user.DisplayName,
                user.EmployeeIdentifier,
                user.IsActive,
                user.UnitId,
                user.UnitId is { } unit ? names.GetValueOrDefault(unit) : null,
                user.Picture is null ? null : UserPictureEntity.Link(user.Id, user.Picture)));

        IReadOnlyList<TeamMember> Named(IEnumerable<Guid> ids) => ids.Where(members.ContainsKey).Select(id => members[id])
            .OrderBy(member => member.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        return new CompanyTeam(
            Named(administrators),
            // a unit put away shows while someone still coordinates it
            units.Where(unit => unit.IsActive || links.Any(link => link.UnitId == unit.Id))
                .Select(unit => new TeamUnit(unit.Id, unit.Name, unit.IsActive, counts.GetValueOrDefault(unit.Id),
                    Named(links.Where(link => link.UnitId == unit.Id).Select(link => link.UserId)))).ToArray(),
            await HistoryAsync(tenant, names, cancellationToken),
            Appoints: false);
    }

    private async Task<IReadOnlyList<TeamEvent>> HistoryAsync(Guid tenant, IReadOnlyDictionary<Guid, string> units, CancellationToken cancellationToken)
    {
        var rows = await db.AuditEntries.AsNoTracking().Where(item => item.TenantId == tenant && Recorded.Contains(item.Action))
            .OrderByDescending(item => item.OccurredAt).Take(HistoryLength).ToListAsync(cancellationToken);
        // a coordination is written as "person:unit"
        var read = rows.Select(row =>
        {
            var parts = row.SubjectId.Split(':', 2);
            return new { row.OccurredAt, row.Action, By = Parsed(row.ActorId), Whose = Parsed(parts[0]), Unit = parts.Length > 1 ? Parsed(parts[1]) : null };
        }).ToArray();
        var ids = read.SelectMany(item => new[] { item.By, item.Whose }).OfType<Guid>().Distinct().ToArray();
        var named = await db.Users.AsNoTracking().Where(user => ids.Contains(user.Id)).Select(user => new { user.Id, user.DisplayName, user.TenantId })
            .ToDictionaryAsync(user => user.Id, user => user.TenantId is null ? SipatOnline.Infrastructure.Chat.ChatNames.Operation : user.DisplayName, cancellationToken);
        string Name(Guid? id) => id is { } known ? named.GetValueOrDefault(known, "Conta excluída") : SipatOnline.Infrastructure.Chat.ChatNames.Operation;
        return read.Select(item => new TeamEvent(item.OccurredAt, item.Action switch
        {
            UserAuditActions.CoordinationGiven => "unit.given",
            UserAuditActions.CoordinationRemoved => "unit.removed",
            UserAuditActions.LevelGiven => "admin.given",
            _ => "admin.removed"
        }, Name(item.By), Name(item.Whose), item.Unit is { } unit ? units.GetValueOrDefault(unit, "Unidade excluída") : null)).ToArray();

        static Guid? Parsed(string value) => Guid.TryParse(value, out var id) ? id : null;
    }
}
