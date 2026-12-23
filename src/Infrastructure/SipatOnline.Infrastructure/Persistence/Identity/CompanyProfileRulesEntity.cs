namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>Which optional profile fields a company requires when creating a participant. No row means all false.</summary>
public sealed class CompanyProfileRulesEntity
{
    public Guid TenantId { get; set; }

    public bool RequireRegistration { get; set; }

    public bool RequireEmail { get; set; }

    public bool RequirePhone { get; set; }

    public bool RequireUnit { get; set; }

    public bool RequireSector { get; set; }
}
