using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformUserQueries(PlatformDbContext dbContext) : IPlatformUserQueries
{
    public async Task<Page<PlatformUserSummary>> PageAsync(PlatformUserSearch search, CancellationToken cancellationToken)
    {
        // only the people of a company: the operators have none to be joined to
        var usersQuery =
            from user in Matching(search)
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
            .Skip(search.Page.Offset)
            .Take(search.Page.Limit)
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

        return search.Page.Of(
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
            totalCount);
    }

    /// <summary>Of the companies of the search, who has its text in their login or name, or in the company's name or key, and has its role.</summary>
    private IQueryable<PlatformIdentityUser> Matching(PlatformUserSearch search)
    {
        var users = dbContext.Users.AsNoTracking().InScope(CompanyScope.Every.Narrow(search.TenantId));
        if (search.Search is { } typed)
        {
            var pattern = SearchPattern.Containing(typed);
            users = users.Where(user =>
                EF.Functions.ILike(user.EmployeeIdentifier, pattern, SearchPattern.Escape) ||
                EF.Functions.ILike(user.DisplayName, pattern, SearchPattern.Escape) ||
                dbContext.Tenants.Any(tenant => tenant.Id == user.TenantId &&
                    (EF.Functions.ILike(tenant.Name, pattern, SearchPattern.Escape) || EF.Functions.ILike(tenant.Key, pattern, SearchPattern.Escape))));
        }

        if (search.Role is { } role)
        {
            var normalizedRole = role.ToUpperInvariant();
            users = users.Where(user => dbContext.UserRoles.Any(given =>
                given.UserId == user.Id && dbContext.Roles.Any(known => known.Id == given.RoleId && known.NormalizedName == normalizedRole)));
        }

        return users;
    }
}
