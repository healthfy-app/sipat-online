namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>
/// A sale the operation made outside the site. It is the platform's own record, not the company's: no company reads it,
/// and it has no foreign key, since the sale outlives the company and keeps the name it had.
/// </summary>
public sealed class DirectSaleEntity
{
    public Guid Id { get; set; }

    public Guid CompanyId { get; set; }

    public string Company { get; set; } = string.Empty;

    public decimal Value { get; set; }

    /// <summary>The people the sale covers, as it was sold; the company's limit of accesses is another number.</summary>
    public int People { get; set; }

    /// <summary>When the money came in or, while it has not, when it is due.</summary>
    public DateOnly Day { get; set; }

    public bool Received { get; set; }

    public string? Note { get; set; }

    public DateTimeOffset CreatedAt { get; set; }
}
