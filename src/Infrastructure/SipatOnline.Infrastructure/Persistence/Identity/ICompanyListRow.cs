namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>What the two lists of a company have in common, its units and its sectors: the same queries keep both.</summary>
public interface ICompanyListRow
{
    Guid Id { get; set; }
    Guid TenantId { get; set; }
    string Name { get; set; }

    /// <summary>Name without accents or case, with normalized spaces; unique per company.</summary>
    string NameKey { get; set; }

    bool IsActive { get; set; }
    DateTimeOffset CreatedAt { get; set; }
}
