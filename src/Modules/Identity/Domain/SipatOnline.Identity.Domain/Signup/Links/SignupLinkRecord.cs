using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Identity.Domain.Signup.Links;

/// <summary>A link of a company, or the door of its login page (<c>AtLogin</c>). Changed with <c>with</c> and saved whole by <c>ISignupLinkStore</c>.</summary>
public sealed record SignupLinkRecord
{
    public Guid Id { get; init; }
    public TenantId TenantId { get; init; }
    public string Name { get; init; } = string.Empty;
    public string KeyHash { get; init; } = string.Empty;
    /// <summary>The key sealed by the application, for the company to see it again; opened by <c>ISignupKeySeal</c>.</summary>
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

    /// <summary>
    /// How the link is at this moment. The door of the login page has no date and no number of places: it is open or closed.
    /// The queries that ask the same of many links, or take a place in one, say it again in SQL.
    /// </summary>
    public SignupLinkSituation SituationAt(DateTimeOffset now) =>
        !IsOpen ? SignupLinkSituation.Closed
        : AtLogin ? SignupLinkSituation.Open
        : ExpiresAt <= now ? SignupLinkSituation.Expired
        : UsedCount >= MaxPeople ? SignupLinkSituation.Full
        : SignupLinkSituation.Open;
}
