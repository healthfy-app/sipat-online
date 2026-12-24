using Microsoft.AspNetCore.Identity;

namespace SipatOnline.Infrastructure.Persistence.Identity;

public sealed class PlatformIdentityUser : IdentityUser<Guid>
{
    public Guid? TenantId { get; set; }

    public string EmployeeIdentifier { get; set; } = string.Empty;

    public string NormalizedEmployeeIdentifier { get; set; } = string.Empty;

    public string DisplayName { get; set; } = string.Empty;

    public DateTimeOffset CreatedAt { get; set; }

    public bool IsActive { get; set; } = true;

    public string? RegistrationNumber { get; set; }

    public string? Phone { get; set; }

    public Guid? UnitId { get; set; }

    public Guid? SectorId { get; set; }

    /// <summary>True once an administrator corrected the name by hand; the HR import then leaves it alone.</summary>
    public bool DisplayNameLocked { get; set; }
}
