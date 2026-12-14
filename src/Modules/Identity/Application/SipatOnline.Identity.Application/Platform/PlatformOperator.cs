namespace SipatOnline.Identity.Application.Platform;

/// <summary>Someone of the operation: the account has no company and reaches every one of them.</summary>
public sealed record PlatformOperator(Guid Id, string LoginIdentifier, string DisplayName, bool IsActive, DateTimeOffset CreatedAt);
