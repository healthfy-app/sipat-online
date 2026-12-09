namespace SipatOnline.Identity.Application.Sessions;

/// <summary>An account as the session reads it: the company it is of, if any, and the roles it holds now.</summary>
public sealed record SessionAccount(
    Guid Id,
    string LoginIdentifier,
    string DisplayName,
    Guid? TenantId,
    bool IsActive,
    IReadOnlyList<string> Roles);
