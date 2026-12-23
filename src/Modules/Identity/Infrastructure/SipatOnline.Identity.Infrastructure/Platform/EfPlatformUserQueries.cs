using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformUserQueries(PlatformDbContext dbContext) : IPlatformUserQueries
{
    public async Task<PlatformUserDirectoryPage> PageAsync(PlatformUserSearch search, CancellationToken cancellationToken)
    {
        var (tenantId, offset, limit) = (search.TenantId, search.Offset, search.Limit);
        var normalizedSearch = search.Search?.ToUpperInvariant();
        var normalizedRole = search.Role?.ToUpperInvariant();
        // only the people of a company: the operators have none to be joined to
        var usersQuery =
            from user in dbContext.Users.AsNoTracking().InScope(CompanyScope.Every.Narrow(tenantId))
            where (normalizedSearch == null ||
                   user.EmployeeIdentifier.ToUpper().Contains(normalizedSearch) ||
                   user.DisplayName.ToUpper().Contains(normalizedSearch) ||
                   dbContext.Tenants.Any(tenant =>
                       tenant.Id == user.TenantId &&
                       (tenant.Name.ToUpper().Contains(normalizedSearch) ||
                        tenant.Key.ToUpper().Contains(normalizedSearch)))) &&
                  (normalizedRole == null ||
                   dbContext.UserRoles.Any(userRole =>
                       userRole.UserId == user.Id &&
                       dbContext.Roles.Any(userRoleDefinition =>
                           userRoleDefinition.Id == userRole.RoleId &&
                           userRoleDefinition.NormalizedName == normalizedRole)))
            join tenant in dbContext.Tenants.AsNoTracking()
                on user.TenantId equals tenant.Id
            orderby tenant.Name, user.DisplayName, user.Id
            select new UserDirectoryRow(
                user.Id,
                tenant.Id,
                tenant.Key,
                tenant.Name,
                user.EmployeeIdentifier,
                user.DisplayName,
                user.IsActive,
                user.CreatedAt);

        var totalCount = await usersQuery.CountAsync(cancellationToken);
        var users = await usersQuery
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);
        var userIds = users.Select(user => user.Id).ToArray();
        var roleAssignments = await (
                from userRole in dbContext.UserRoles.AsNoTracking()
                where userIds.Contains(userRole.UserId)
                join directoryRole in dbContext.Roles.AsNoTracking()
                    on userRole.RoleId equals directoryRole.Id
                where directoryRole.Name != null
                select new UserRoleRow(userRole.UserId, directoryRole.Name!))
            .ToListAsync(cancellationToken);
        var rolesByUser = roleAssignments
            .GroupBy(assignment => assignment.UserId)
            .ToDictionary(
                group => group.Key,
                group => (IReadOnlyList<string>)group
                    .Select(assignment => assignment.RoleName)
                    .Order(StringComparer.Ordinal)
                    .ToArray());

        return new PlatformUserDirectoryPage(
            users.Select(user => new PlatformUserSummary(
                user.Id,
                user.TenantId,
                user.TenantKey,
                user.TenantName,
                user.LoginIdentifier,
                user.DisplayName,
                rolesByUser.GetValueOrDefault(user.Id, []),
                user.IsActive,
                user.CreatedAt))
                .ToArray(),
            offset,
            limit,
            totalCount);
    }
}
