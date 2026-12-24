using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The accounts of every company, for the operation; the role asked is an administrator's or a participant's.</summary>
public sealed class ListPlatformUsers(PlatformOperatorCheck operation, IPlatformUserQueries users) : IUseCase<ListPlatformUsersQuery, Page<PlatformUserSummary>>
{
    private static readonly string[] Roles = [PlatformRoles.ClientAdmin, PlatformRoles.Participant];

    public async Task<Result<Page<PlatformUserSummary>>> HandleAsync(ListPlatformUsersQuery query, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotSeeUsers;
        var search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim();
        var role = string.IsNullOrWhiteSpace(query.Role) ? null : query.Role.Trim();
        var page = new PageRequest(query.Offset, query.Limit);
        if (query.TenantId == Guid.Empty || !page.IsValid ||
            search is { Length: > PlatformDirectoryErrors.MaximumSearchLength } ||
            role is not null && !Roles.Contains(role, StringComparer.OrdinalIgnoreCase))
            return PlatformDirectoryErrors.UsersPageInvalid;

        return Result<Page<PlatformUserSummary>>.Success(
            await users.PageAsync(new PlatformUserSearch(query.TenantId, search, role, page), cancellationToken));
    }
}
