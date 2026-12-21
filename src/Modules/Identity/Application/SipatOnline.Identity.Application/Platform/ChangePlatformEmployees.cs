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
    IApplicationUnitOfWork unitOfWork,
    IAuditTrail audit,
    TimeProvider clock) : IUseCase<ChangePlatformEmployeesCommand, PlatformEmployeeStatusChange>
{
    public async Task<Result<PlatformEmployeeStatusChange>> HandleAsync(ChangePlatformEmployeesCommand command, CancellationToken cancellationToken)
    {
        if (!operation.Allowed) return Result<PlatformEmployeeStatusChange>.Failure(PlatformDirectoryErrors.CannotChangeEmployees);
        var ids = (command.UserIds ?? []).Where(id => id != Guid.Empty).Distinct().ToArray();
        if (command.TenantId == Guid.Empty || ids.Length == 0 || ids.Length > PlatformDirectoryErrors.MaximumStatusBatch)
            return Result<PlatformEmployeeStatusChange>.Failure(PlatformDirectoryErrors.BatchInvalid);
        if (string.IsNullOrWhiteSpace(operation.ActorId)) return Result<PlatformEmployeeStatusChange>.Failure(PlatformDirectoryErrors.ActorRequired);

        await using var transaction = await unitOfWork.BeginTransactionAsync(cancellationToken);
        if (!await companies.ExistsAsync(command.TenantId, cancellationToken))
            return Result<PlatformEmployeeStatusChange>.Failure(PlatformDirectoryErrors.CompanyNotFound);
        var tenant = new TenantId(command.TenantId);
        var outcome = command.IsActive
            ? await access.ReactivateAsync(tenant, ids, told: true, cancellationToken)
            : await access.DeactivateAsync(tenant, ids, cancellationToken);
        if (!outcome.IsSuccess) return Result<PlatformEmployeeStatusChange>.Failure(outcome.Error);

        foreach (var userId in outcome.Value)
        {
            await audit.WriteAsync(new AuditRecord(operation.ActorId, tenant,
                command.IsActive ? "identity.user.activated" : "identity.user.deactivated", "user", userId.ToString("D"), clock.GetUtcNow()), cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return Result<PlatformEmployeeStatusChange>.Success(new PlatformEmployeeStatusChange(ids.Length, outcome.Value.Count));
    }
}
