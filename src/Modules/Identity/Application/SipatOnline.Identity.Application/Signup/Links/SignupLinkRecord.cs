using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup.Links;

/// <summary>A link, or the door of the login page, as its company keeps it. Changed with <c>with</c> and saved whole by <see cref="ISignupLinkStore"/>.</summary>
public sealed record SignupLinkRecord
{
    public Guid Id { get; init; }
    public TenantId TenantId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string KeyHash { get; init; } = string.Empty;
    /// <summary>The key sealed by the application, for the company to see it again; opened by <see cref="ISignupKeySeal"/>.</summary>
    public string KeySealed { get; init; } = string.Empty;
    public DateTimeOffset KeyChangedAt { get; init; }
    public bool AtLogin { get; init; }
    public bool IsOpen { get; init; } = true;
    public DateTimeOffset ExpiresAt { get; init; }
    public int UsedCount { get; init; }
    public int MaxPeople { get; init; }
    public int Misses { get; init; }
    public SignupGate Gate { get; init; }
    public bool Instant { get; init; }
    public bool AskPlace { get; init; } = true;
    public Guid? UnitId { get; init; }
    public Guid? SectorId { get; init; }
    public SignupField Registration { get; init; }
    public SignupField Email { get; init; }
    public SignupField Phone { get; init; }
    public SignupField Picture { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public Guid CreatedBy { get; init; }
}
