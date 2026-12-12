namespace SipatOnline.Infrastructure.Tenancy;

/// <summary>A purchase made on the site. It belongs to no company: once paid and activated, it opens one.</summary>
public sealed class SiteOrderEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    public int Status { get; set; }

    /// <summary>The plan, as the companies keep theirs (<see cref="TenantEntity.Plan"/>).</summary>
    public int Plan { get; set; }

    /// <summary>The top of the bracket of people that was bought.</summary>
    public int People { get; set; }

    public decimal Value { get; set; }

    public string Cnpj { get; set; } = string.Empty;

    public string Company { get; set; } = string.Empty;

    /// <summary>The address the buyer chose for the portal.</summary>
    public string Key { get; set; } = string.Empty;

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public int Method { get; set; }

    /// <summary>The last charge made for the order, by its id at the gateway; null until there is one.</summary>
    public string? ChargeId { get; set; }

    public string? ChargePageUrl { get; set; }

    public string? BoletoUrl { get; set; }

    public string? PixCode { get; set; }

    public DateTimeOffset? PaidAt { get; set; }

    /// <summary>The company it opened. No foreign key: the sale outlives the company.</summary>
    public Guid? OpenedCompanyId { get; set; }

    /// <summary>When the e-mails of a paid order are to be tried next; null when there is none to send.</summary>
    public DateTimeOffset? MailDueAt { get; set; }

    public int MailAttempts { get; set; }
}
