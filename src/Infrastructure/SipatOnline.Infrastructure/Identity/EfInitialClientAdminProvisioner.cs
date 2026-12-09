using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Tenancy.Application.Provisioning;

namespace SipatOnline.Infrastructure.Identity;

public sealed class EfInitialClientAdminProvisioner(
    PlatformDbContext dbContext,
    UserManager<PlatformIdentityUser> userManager,
    ICurrentActor actor,
    IAuditTrail audit,
    TimeProvider timeProvider) : IInitialClientAdminProvisioner
{
    // the login is taken: a conflict with what exists, not a mistake in what was sent
    private static readonly DomainError DuplicateLogin =
        new("identity.login_identifier.duplicate", "Já existe uma conta com esse login nesta empresa.", ErrorKind.Conflict);

    public async Task<Result<Guid>> ProvisionAsync(
        TenantId tenantId,
        string? loginIdentifier,
        string? displayName,
        string? initialPassword,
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
            return Failure("identity.initial_admin.invalid", "Os dados do administrador inicial são obrigatórios.");
        }

        var duplicate = await dbContext.Users.AnyAsync(
            user => user.TenantId == tenantId.Value &&
                    user.NormalizedEmployeeIdentifier == identifierResult.Value.NormalizedValue,
            cancellationToken);
        if (duplicate)
        {
            return Result<Guid>.Failure(DuplicateLogin);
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
                return Failure(
                    invalidPassword ? "identity.password.invalid" : "identity.initial_admin.create_failed",
                    invalidPassword
                        ? "A senha não atende aos requisitos de segurança."
                        : "Não foi possível criar o administrador inicial.");
            }

            // the admin also takes the trainings of its company
            var roleResult = await userManager.AddToRolesAsync(account, [PlatformRoles.ClientAdmin, PlatformRoles.Participant]);
            if (!roleResult.Succeeded)
            {
                return Failure(
                    "identity.initial_admin.role_failed",
                    "Não foi possível atribuir o perfil de administrador da empresa.");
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
            return Result<Guid>.Failure(DuplicateLogin);
        }

        // the history of the company starts with who was given it
        await audit.WriteAsync(new AuditRecord(actor.UserId ?? "system", tenantId, UserApplicationService.LevelGiven, "user",
            account.Id.ToString("D"), timeProvider.GetUtcNow()), cancellationToken);
        return Result<Guid>.Success(account.Id);
    }

    private static Result<Guid> Failure(string code, string message) =>
        Result<Guid>.Failure(new DomainError(code, message));
}
