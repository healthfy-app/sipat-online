using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;

namespace SipatOnline.Infrastructure.Identity;

public sealed class EfUserAccountStore(
    PlatformDbContext dbContext,
    UserManager<PlatformIdentityUser> userManager) : IUserAccountStore
{
    public async Task<Result<User>> CreateAsync(
        User user,
        string initialPassword,
        string role,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (role == PlatformRoles.Participant && user.IsActive &&
            await Tenancy.PeopleLimit.CheckAsync(dbContext, user.TenantId.Value, 1, cancellationToken) is { } full)
        {
            return Result<User>.Failure(full);
        }

        var identityUser = new PlatformIdentityUser
        {
            Id = user.Id.Value,
            UserName = $"account-{user.Id.Value:N}",
            TenantId = user.TenantId.Value,
            EmployeeIdentifier = user.LoginIdentifier.Value,
            NormalizedEmployeeIdentifier = user.LoginIdentifier.NormalizedValue,
            DisplayName = user.DisplayName.Value,
            CreatedAt = user.CreatedAt,
            IsActive = user.IsActive
        };

        try
        {
            var createResult = await userManager.CreateAsync(identityUser, initialPassword);
            if (!createResult.Succeeded)
            {
                return Result<User>.Failure(MapIdentityErrors(createResult));
            }

            // a company admin also takes the trainings, so it gets the Participant role too
            var roleResult = role is PlatformRoles.ClientAdmin or PlatformRoles.SuperAdmin
                ? await userManager.AddToRolesAsync(identityUser, [role, PlatformRoles.Participant])
                : await userManager.AddToRoleAsync(identityUser, role);
            if (!roleResult.Succeeded)
            {
                return Result<User>.Failure(
                    new DomainError("identity.role.assignment_failed", "Não foi possível atribuir o perfil."));
            }
        }
        catch (DbUpdateException exception) when (
            exception.InnerException is PostgresException
            {
                SqlState: PostgresErrorCodes.UniqueViolation,
                ConstraintName: "UX_Users_Tenant_LoginIdentifier"
            })
        {
            dbContext.Entry(identityUser).State = EntityState.Detached;
            return Result<User>.Failure(
                new DomainError(
                    "identity.login_identifier.duplicate",
                    "Já existe uma conta com esse login nesta empresa."));
        }

        return Result<User>.Success(user);
    }

    public async Task<User?> FindAsync(
        TenantId tenantId,
        UserId userId,
        CancellationToken cancellationToken)
    {
        var identityUser = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(
                user => user.Id == userId.Value && user.TenantId == tenantId.Value,
                cancellationToken);
        return identityUser is null ? null : ToDomain(identityUser);
    }

    public async Task<UserAccountPage> ListAsync(
        TenantId tenantId,
        int offset,
        int limit,
        CancellationToken cancellationToken)
    {
        var tenantUsers = dbContext.Users
            .AsNoTracking()
            .Where(user => user.TenantId == tenantId.Value);
        var totalCount = await tenantUsers.CountAsync(cancellationToken);
        var users = await tenantUsers
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return new UserAccountPage(
            users.Select(ToDomain).ToArray(),
            offset,
            limit,
            totalCount);
    }

    public async Task<UserAccountPage> ListParticipantsAsync(
        TenantId tenantId,
        int offset,
        int limit,
        Guid? unitId,
        CancellationToken cancellationToken)
    {
        var participantRoleId = await dbContext.Roles.AsNoTracking()
            .Where(role => role.NormalizedName == PlatformRoles.Participant.ToUpperInvariant())
            .Select(role => (Guid?)role.Id)
            .SingleOrDefaultAsync(cancellationToken);
        if (participantRoleId is null)
        {
            return new UserAccountPage([], offset, limit, 0);
        }

        var participants = dbContext.Users
            .AsNoTracking()
            .Where(user => user.TenantId == tenantId.Value &&
                           dbContext.UserRoles.Any(role =>
                               role.UserId == user.Id && role.RoleId == participantRoleId.Value))
            .WithoutAdmins(dbContext);
        if (unitId is Guid unit) participants = participants.Where(user => user.UnitId == unit);
        var totalCount = await participants.CountAsync(cancellationToken);
        var users = await participants
            .OrderBy(user => user.DisplayName)
            .ThenBy(user => user.Id)
            .Skip(offset)
            .Take(limit)
            .ToListAsync(cancellationToken);

        return new UserAccountPage(
            users.Select(ToDomain).ToArray(),
            offset,
            limit,
            totalCount);
    }

    public async Task<Result<User>> UpdateAsync(User user, CancellationToken cancellationToken)
    {
        var identityUser = await dbContext.Users.SingleOrDefaultAsync(
            account => account.Id == user.Id.Value && account.TenantId == user.TenantId.Value,
            cancellationToken);
        if (identityUser is null)
        {
            return Result<User>.Failure(
                new DomainError("user.not_found", "O usuário não foi encontrado."));
        }

        if (!string.Equals(identityUser.DisplayName, user.DisplayName.Value, StringComparison.Ordinal))
        {
            identityUser.DisplayName = user.DisplayName.Value;
            identityUser.DisplayNameLocked = true;
        }

        // coming back takes a place again, when the person is one of those that count
        if (!identityUser.IsActive && user.IsActive &&
            await dbContext.Users.Where(account => account.Id == identityUser.Id && dbContext.UserRoles.Any(link => link.UserId == account.Id &&
                dbContext.Roles.Any(role => role.Id == link.RoleId && role.NormalizedName == PlatformRoles.Participant.ToUpper())))
                .WithoutAdmins(dbContext).AnyAsync(cancellationToken) &&
            await Tenancy.PeopleLimit.CheckAsync(dbContext, user.TenantId.Value, 1, cancellationToken) is { } full)
        {
            return Result<User>.Failure(full);
        }

        var deactivated = identityUser.IsActive && !user.IsActive;
        identityUser.IsActive = user.IsActive;
        // a deactivated account's open sessions end with it: the new stamp makes their cookies stop being accepted
        var updateResult = deactivated
            ? await userManager.UpdateSecurityStampAsync(identityUser)
            : await userManager.UpdateAsync(identityUser);
        return updateResult.Succeeded
            ? Result<User>.Success(user)
            : Result<User>.Failure(
                new DomainError("identity.user.update_failed", "Não foi possível atualizar o usuário."));
    }

    public Task<bool> IsAdministratorAsync(TenantId tenantId, UserId userId, CancellationToken cancellationToken) =>
        dbContext.Users.Where(user => user.Id == userId.Value && user.TenantId == tenantId.Value)
            .OnlyAdmins(dbContext).AnyAsync(cancellationToken);

    public async Task<bool> OthersAdministerAsync(TenantId tenantId, UserId leaving, CancellationToken cancellationToken)
    {
        await AdminAccounts.LockCompanyAsync(dbContext, tenantId.Value, cancellationToken);
        return await AdminAccounts.OthersAdministerAsync(dbContext, tenantId.Value, [leaving.Value], cancellationToken);
    }

    private static DomainError MapIdentityErrors(IdentityResult result)
    {
        if (result.Errors.Any(error =>
                error.Code is "DuplicateUserName" or "DuplicateEmail"))
        {
            return new DomainError(
                "identity.login_identifier.duplicate",
                "Já existe uma conta com esse login nesta empresa.");
        }

        if (result.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal)))
        {
            return new DomainError(
                "identity.password.invalid",
                "A senha não atende aos requisitos de segurança.");
        }

        return new DomainError(
            "identity.user.create_failed",
            "Não foi possível criar a conta.");
    }

    private static User ToDomain(PlatformIdentityUser identityUser)
    {
        if (identityUser.TenantId is not { } tenantId)
        {
            throw new InvalidOperationException(
                $"User {identityUser.Id:D} is a platform operator and cannot be loaded as a tenant account.");
        }

        var result = User.Reconstitute(
            new UserId(identityUser.Id),
            new TenantId(tenantId),
            identityUser.EmployeeIdentifier,
            identityUser.DisplayName,
            identityUser.CreatedAt,
            identityUser.IsActive);
        if (!result.IsSuccess)
        {
            throw new InvalidOperationException(
                $"User {identityUser.Id:D} has invalid persisted data: {result.Error.Code}.");
        }

        return result.Value;
    }
}
