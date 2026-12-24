using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Users;

/// <summary>
/// Someone's account in a company. Every way in makes it here (one by one, the operation, the first administrator, the
/// HR sheet and the signup), so a new account and one read back are checked by the same rules.
/// </summary>
public sealed class User
{
    private User(UserId id, TenantId tenantId, LoginIdentifier loginIdentifier, DisplayName displayName, DateTimeOffset createdAt, bool isActive)
    {
        Id = id;
        TenantId = tenantId;
        LoginIdentifier = loginIdentifier;
        DisplayName = displayName;
        CreatedAt = createdAt;
        IsActive = isActive;
    }

    public UserId Id { get; }
    public TenantId TenantId { get; }
    public LoginIdentifier LoginIdentifier { get; }
    public DisplayName DisplayName { get; private set; }
    public DateTimeOffset CreatedAt { get; }

    /// <summary>Whether they still have the access. It is given and taken for many at once, with the company held, so not here.</summary>
    public bool IsActive { get; }

    /// <summary>A new account, with the access.</summary>
    public static Result<User> Create(TenantId tenantId, string? loginIdentifier, string? displayName, DateTimeOffset createdAt) =>
        Reconstitute(UserId.New(), tenantId, loginIdentifier, displayName, createdAt, isActive: true);

    /// <summary>An account as it is kept.</summary>
    public static Result<User> Reconstitute(
        UserId id, TenantId tenantId, string? loginIdentifier, string? displayName, DateTimeOffset createdAt, bool isActive)
    {
        if (id.IsEmpty) return UserErrors.IdRequired;
        if (tenantId.IsEmpty) return UserErrors.TenantRequired;
        if (createdAt == default) return UserErrors.CreatedAtRequired;
        var login = LoginIdentifier.Create(loginIdentifier);
        if (!login.IsSuccess) return login.Error;
        var name = DisplayName.Create(displayName);
        return name.Map(shown => new User(id, tenantId, login.Value, shown, createdAt, isActive));
    }

    public Result<User> Rename(string? displayName)
    {
        if (!IsActive) return UserErrors.Inactive;
        return DisplayName.Create(displayName).Map(name =>
        {
            DisplayName = name;
            return this;
        });
    }
}
