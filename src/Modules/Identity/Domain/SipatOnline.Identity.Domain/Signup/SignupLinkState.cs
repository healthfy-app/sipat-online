using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Signup;

/// <summary>A link of the company, or the door of its login page (<c>AtLogin</c>), as the signup reads it.</summary>
public sealed record SignupLinkState(
    Guid Id,
    TenantId TenantId,
    string Name,
    string KeyHash,
    bool AtLogin,
    bool IsOpen,
    DateTimeOffset ExpiresAt,
    int UsedCount,
    int MaxPeople,
    SignupGate Gate,
    bool Instant,
    bool AskPlace,
    Guid? UnitId,
    Guid? SectorId,
    SignupField Registration,
    SignupField Email,
    SignupField Phone,
    SignupField Picture);
