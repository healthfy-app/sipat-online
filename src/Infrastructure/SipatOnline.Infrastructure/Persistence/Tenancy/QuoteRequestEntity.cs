namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>A quote made on the site, with who asked for it (RAFA-0004). It belongs to no company: it may become one.</summary>
public sealed class QuoteRequestEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset RequestedAt { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string? Company { get; set; }

    public string? Cnpj { get; set; }

    /// <summary>The plan, as the companies keep theirs (<see cref="TenantEntity.Plan"/>).</summary>
    public int Plan { get; set; }

    /// <summary>The top of the bracket of people the quote is for.</summary>
    public int People { get; set; }

    public decimal Value { get; set; }

    /// <summary>The number printed on the PDF, which the buyer quotes back.</summary>
    public string Number { get; set; } = string.Empty;

    /// <summary>"pdf", "email", or "email-held" when the site's limit held the e-mail back. Whether an e-mail asked left is in its SiteMails row.</summary>
    public string Delivery { get; set; } = string.Empty;

    /// <summary>"planos" (the home page) or "compra" (the checkout).</summary>
    public string Origin { get; set; } = string.Empty;
}
