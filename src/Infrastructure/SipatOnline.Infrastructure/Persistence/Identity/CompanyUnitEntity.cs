namespace SipatOnline.Infrastructure.Persistence.Identity;

/// <summary>A unit (plant, branch) of one company; picked from a list, never created by the HR import.</summary>
public sealed class CompanyUnitEntity : ICompanyListRow
{
    public Guid Id { get; set; }

    public Guid TenantId { get; set; }

    public string Name { get; set; } = string.Empty;

    /// <summary>Name without accents or case, with normalized spaces; unique per company.</summary>
    public string NameKey { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>The operation left this unit out of the company's chat: it has no group of its own.</summary>
    public bool ChatDisabled { get; set; }

    /// <summary>The IBGE code of the city the unit is in, for the operation's map; none until the operation says it.</summary>
    public int? CityCode { get; set; }

    public string? Contact { get; set; }

    public string? Address { get; set; }
}
