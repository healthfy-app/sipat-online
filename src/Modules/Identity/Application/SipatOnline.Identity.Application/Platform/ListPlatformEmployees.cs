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
        if (!operation.Allowed) return Result<PlatformCompanyEmployeePage>.Failure(PlatformDirectoryErrors.CannotSeeEmployees);
        if (query.TenantId == Guid.Empty || query.Offset < 0 || query.Limit is < 1 or > PlatformDirectoryErrors.MaximumPageSize ||
            query.Search is { Length: > PlatformDirectoryErrors.MaximumSearchLength })
            return Result<PlatformCompanyEmployeePage>.Failure(PlatformDirectoryErrors.EmployeesPageInvalid);

        var page = await employees.PageAsync(
            new PlatformEmployeeSearch(query.TenantId, query.Scope, query.Search, query.IncludeInactive, query.Offset, query.Limit), cancellationToken);
        return page is null
            ? Result<PlatformCompanyEmployeePage>.Failure(PlatformDirectoryErrors.CompanyNotFound)
            : Result<PlatformCompanyEmployeePage>.Success(page);
    }
}
