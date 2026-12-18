using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Tenancy.Application.Partners;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Identity.Infrastructure.Adapters;

public sealed class EfInitialClientAdminProvisioner(
    PlatformDbContext dbContext,
    UserManager<PlatformIdentityUser> userManager,
    ICurrentActor actor,
    IAuditTrail audit,
    TimeProvider timeProvider) : IInitialClientAdminProvisioner, IPartnerManagerProvisioner
{
    // the admin also takes the trainings of its company
    public Task<Result<Guid>> ProvisionAsync(TenantId tenantId, string? loginIdentifier, string? displayName, string? initialPassword,
        CancellationToken cancellationToken) =>
        AccountAsync(tenantId, loginIdentifier, displayName, initialPassword, [PlatformRoles.ClientAdmin, PlatformRoles.Participant],
            cancellationToken);

    // a manager of a partner takes care of its companies and takes no training
    Task<Result<Guid>> IPartnerManagerProvisioner.ProvisionAsync(TenantId partnerId, string? loginIdentifier, string? displayName,
        string? password, CancellationToken cancellationToken) =>
        AccountAsync(partnerId, loginIdentifier, displayName, password, [PlatformRoles.PartnerManager], cancellationToken);

    // the login is taken: a conflict with what exists, not a mistake in what was sent
    private async Task<Result<Guid>> AccountAsync(
        TenantId tenantId,
        string? loginIdentifier,
        string? displayName,
        string? initialPassword,
        string[] roles,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var identifierResult = LoginIdentifier.Create(loginIdentifier);
        if (!identifierResult.IsSuccess)
        {
            return Result<Guid>.Failure(identifierResult.Error);
        }

        var nameResult = DisplayName.Create(displayName);
        if (!nameResult.IsSuccess)
        {
            return Result<Guid>.Failure(nameResult.Error);
        }

        if (tenantId.IsEmpty || string.IsNullOrEmpty(initialPassword))
        {
            return Result<Guid>.Failure(InitialAdminErrors.Missing);
        }

        var duplicate = await dbContext.Users.AnyAsync(
            user => user.TenantId == tenantId.Value &&
                    user.NormalizedEmployeeIdentifier == identifierResult.Value.NormalizedValue,
            cancellationToken);
        if (duplicate)
        {
            return Result<Guid>.Failure(InitialAdminErrors.DuplicateLogin);
        }

        var account = new PlatformIdentityUser
        {
            Id = Guid.NewGuid(),
            UserName = $"account-{Guid.NewGuid():N}",
            TenantId = tenantId.Value,
            EmployeeIdentifier = identifierResult.Value.Value,
            NormalizedEmployeeIdentifier = identifierResult.Value.NormalizedValue,
            DisplayName = nameResult.Value.Value,
            CreatedAt = timeProvider.GetUtcNow(),
            IsActive = true
        };

        try
        {
            var createResult = await userManager.CreateAsync(account, initialPassword);
            if (!createResult.Succeeded)
            {
                var invalidPassword = createResult.Errors.Any(error =>
                    error.Code.StartsWith("Password", StringComparison.Ordinal));
                return Result<Guid>.Failure(invalidPassword ? InitialAdminErrors.PasswordInvalid : InitialAdminErrors.CreateFailed);
            }

            var roleResult = await userManager.AddToRolesAsync(account, roles);
            if (!roleResult.Succeeded)
            {
                return Result<Guid>.Failure(InitialAdminErrors.RoleFailed);
            }
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "UX_Users_Tenant_LoginIdentifier"
            })
        {
            dbContext.Entry(account).State = EntityState.Detached;
            return Result<Guid>.Failure(InitialAdminErrors.DuplicateLogin);
        }

        // the history of the company starts with who was given it
        await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantId, UserAuditActions.LevelGiven, "user",
            account.Id.ToString("D"), timeProvider.GetUtcNow()), cancellationToken);
        return Result<Guid>.Success(account.Id);
    }
}
