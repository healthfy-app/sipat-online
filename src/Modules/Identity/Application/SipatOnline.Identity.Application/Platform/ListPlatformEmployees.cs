using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The people of one company with their progress, for the operation.</summary>
public sealed class ListPlatformEmployees(PlatformOperatorCheck operation, IPlatformEmployeeQueries employees)
    : IUseCase<ListPlatformEmployeesQuery, PlatformCompanyEmployeePage>
{
    public async Task<Result<PlatformCompanyEmployeePage>> HandleAsync(ListPlatformEmployeesQuery query, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotSeeEmployees;
        var page = new PageRequest(query.Offset, query.Limit);
        if (query.TenantId == Guid.Empty || !page.IsValid || query.Search is { Length: > PlatformDirectoryErrors.MaximumSearchLength })
            return PlatformDirectoryErrors.EmployeesPageInvalid;

        return await employees.PageAsync(
                new PlatformEmployeeSearch(query.TenantId, query.Scope, query.Search, query.IncludeInactive, page), cancellationToken) is { } found
            ? Result<PlatformCompanyEmployeePage>.Success(found)
            : PlatformDirectoryErrors.CompanyNotFound;
    }
}
