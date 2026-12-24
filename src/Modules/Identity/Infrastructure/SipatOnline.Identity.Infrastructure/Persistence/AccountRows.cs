using Microsoft.AspNetCore.Identity;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Users;
using SipatOnline.Identity.Domain.Users;
using SipatOnline.Infrastructure.Persistence.Identity;

namespace SipatOnline.Identity.Infrastructure.Persistence;

/// <summary>An account between the domain and its row.</summary>
internal static class AccountRows
{
    /// <summary>A new account, without the password: <c>UserManager.CreateAsync</c> gives it.</summary>
    public static PlatformIdentityUser NewRow(User account) => NewAccountRow.Of(
        account.Id.Value,
        account.TenantId.Value,
        account.LoginIdentifier.Value,
        account.LoginIdentifier.NormalizedValue,
        account.DisplayName.Value,
        account.CreatedAt,
        account.IsActive);

    /// <summary>Someone new with the password already hashed, with what <c>UserManager.CreateAsync</c> would fill in.</summary>
    public static PlatformIdentityUser NewRow(NewParticipant person, string passwordHash, UserManager<PlatformIdentityUser> users)
    {
        var row = NewRow(person.Account);
        row.RegistrationNumber = person.RegistrationNumber;
        row.Email = person.Email;
        row.Phone = person.Phone;
        row.UnitId = person.UnitId;
        row.SectorId = person.SectorId;
        return NewAccountRow.Complete(row, users, passwordHash);
    }

    /// <summary>The account as it is kept. An operator of the platform has no company, and is not one.</summary>
    public static User ToDomain(PlatformIdentityUser row)
    {
        if (row.TenantId is not { } tenantId)
            throw new InvalidOperationException($"User {row.Id:D} is a platform operator and cannot be loaded as a tenant account.");
        var account = User.Reconstitute(
            new UserId(row.Id), new TenantId(tenantId), row.EmployeeIdentifier, row.DisplayName, row.CreatedAt, row.IsActive);
        return account.IsSuccess
            ? account.Value
            : throw new InvalidOperationException($"User {row.Id:D} has invalid persisted data: {account.Error.Code}.");
    }
}
