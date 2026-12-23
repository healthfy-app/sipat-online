namespace SipatOnline.Infrastructure.Persistence.Identity.Signup;

/// <summary>A person the HR said is of the company. Each line lets one person in, once.</summary>
public sealed class SignupRosterEntity
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string RegistrationNumber { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public Guid? UserId { get; set; }

    public DateTimeOffset? ClaimedAt { get; set; }
}
