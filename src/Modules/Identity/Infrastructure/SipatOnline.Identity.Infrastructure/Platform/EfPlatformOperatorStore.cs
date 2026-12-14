using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application;
using SipatOnline.Identity.Application.Platform;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure;
using SipatOnline.Infrastructure.Identity;

namespace SipatOnline.Identity.Infrastructure.Platform;

public sealed class EfPlatformOperatorStore(PlatformDbContext dbContext, UserManager<PlatformIdentityUser> userManager) : IPlatformOperatorStore
{
    public async Task<IReadOnlyList<PlatformOperator>> ListAsync(CancellationToken cancellationToken) =>
        await (from user in dbContext.Users.AsNoTracking()
               join userRole in dbContext.UserRoles on user.Id equals userRole.UserId
               join role in dbContext.Roles on userRole.RoleId equals role.Id
               where user.TenantId == null && role.Name == PlatformRoles.PlatformOperator
               orderby user.DisplayName, user.Id
               select new PlatformOperator(user.Id, user.EmployeeIdentifier, user.DisplayName, user.IsActive, user.CreatedAt))
            .ToListAsync(cancellationToken);

    public async Task<Result<PlatformOperator>> AddAsync(PlatformOperator account, string initialPassword, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var user = new PlatformIdentityUser
        {
            Id = account.Id,
            UserName = $"account-{account.Id:N}",
            TenantId = null,
            EmployeeIdentifier = account.LoginIdentifier,
            NormalizedEmployeeIdentifier = LoginIdentifier.Create(account.LoginIdentifier).Value.NormalizedValue,
            DisplayName = account.DisplayName,
            CreatedAt = account.CreatedAt,
            IsActive = account.IsActive
        };

        try
        {
            var created = await userManager.CreateAsync(user, initialPassword);
            if (!created.Succeeded)
            {
                return Result<PlatformOperator>.Failure(created.Errors.Any(error => error.Code.StartsWith("Password", StringComparison.Ordinal))
                    ? IdentityErrors.WeakPassword
                    : IdentityErrors.CreateFailed);
            }
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "UX_PlatformOperators_LoginIdentifier"
        })
        {
            dbContext.Entry(user).State = EntityState.Detached;
            return Result<PlatformOperator>.Failure(PlatformOperatorErrors.DuplicateLogin);
        }

        var given = await userManager.AddToRoleAsync(user, PlatformRoles.PlatformOperator);
        return given.Succeeded ? Result<PlatformOperator>.Success(account) : Result<PlatformOperator>.Failure(IdentityErrors.RoleNotGiven);
    }
}
