namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>A sector of one company; picked from a list, never created by the HR import.</summary>
public sealed class CompanySectorEntity : ICompanyListRow
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Name without accents or case, with normalized spaces; unique per company.</summary>
    public string NameKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }
}
