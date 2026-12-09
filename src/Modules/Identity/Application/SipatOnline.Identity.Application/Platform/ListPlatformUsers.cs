using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The accounts of every company, for the operation; the role asked is an administrator's or a participant's.</summary>
public sealed class ListPlatformUsers(PlatformOperatorCheck operation, IPlatformUserQueries users) : IUseCase<ListPlatformUsersQuery, PlatformUserDirectoryPage>
{
    private static readonly string[] Roles = [PlatformRoles.ClientAdmin, PlatformRoles.Participant];

    public async Task<Result<PlatformUserDirectoryPage>> HandleAsync(ListPlatformUsersQuery query, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return Result<PlatformUserDirectoryPage>.Failure(PlatformDirectoryErrors.CannotSeeUsers);
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var role = string.IsNullOrWhiteSpace(query.Role) ? null : query.Role.Trim();
        if (query.TenantId == Guid.Empty || query.Offset < 0 || query.Limit is < 1 or > PlatformDirectoryErrors.MaximumPageSize ||
            search is { Length: > PlatformDirectoryErrors.MaximumSearchLength } ||
            role is not null && !Roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            return Result<PlatformUserDirectoryPage>.Failure(PlatformDirectoryErrors.UsersPageInvalid);

        return Result<PlatformUserDirectoryPage>.Success(
            await users.PageAsync(new PlatformUserSearch(query.TenantId, search, role, query.Offset, query.Limit), cancellationToken));
    }
}
