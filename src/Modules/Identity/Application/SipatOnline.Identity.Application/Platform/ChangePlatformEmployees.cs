using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Accounts;
using SipatOnline.Identity.Application.Users;

namespace SipatOnline.Identity.Application.Platform;

/// <summary>The operator activates or deactivates several participants of a company at once, with one history entry each.</summary>
public sealed class ChangePlatformEmployees(
    PlatformOperatorCheck operation,
    IPlatformCompanyQueries companies,
    AccountAccess access,
    AuditedChange audited,
    AuditLines lines) : IUseCase<ChangePlatformEmployeesCommand, PlatformEmployeeStatusChange>
{
    public async Task<Result<PlatformEmployeeStatusChange>> HandleAsync(ChangePlatformEmployeesCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return PlatformDirectoryErrors.CannotChangeEmployees;
        var ids = (command.UserIds ?? []).Where(id => id != Guid.Empty).Distinct().ToArray();
        if (command.TenantId == Guid.Empty || ids.Length == 0 || ids.Length > PlatformDirectoryErrors.MaximumStatusBatch)
            return PlatformDirectoryErrors.BatchInvalid;
        if (string.IsNullOrWhiteSpace(operation.ActorId)) return PlatformDirectoryErrors.ActorRequired;
        if (!await companies.ExistsAsync(command.TenantId, cancellationToken)) return PlatformDirectoryErrors.CompanyNotFound;

        var tenant = new TenantId(command.TenantId);
        var changed = await audited.RunAsync(
            token => command.IsActive
                ? access.ReactivateAsync(tenant, ids, told: true, token)
                : access.DeactivateAsync(tenant, ids, token),
            change => lines.Access(tenant, command.IsActive ? UserAuditActions.Activated : UserAuditActions.Deactivated, change),
            cancellationToken);
        return changed.Map(change => new PlatformEmployeeStatusChange(ids.Length, change.Changed.Count));
    }
}
