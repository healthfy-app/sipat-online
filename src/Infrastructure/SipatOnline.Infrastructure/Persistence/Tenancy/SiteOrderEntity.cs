namespace SipatOnline.Infrastructure.Persistence.Tenancy;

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

    /// <summary>The line of digits of the boleto, and the day it falls due; null for any other charge.</summary>
    public string? BoletoLine { get; set; }

    public DateOnly? BoletoDueOn { get; set; }

    /// <summary>Until when the last charge can be paid; for a card typed on the site, until when its answer is waited for.</summary>
    public DateTimeOffset? ChargeUntil { get; set; }

    /// <summary>How many times a card was typed on the site for the order, until December of 2026; the card is now typed on the gateway's page.</summary>
    public int CardAttempts { get; set; }

    public DateTimeOffset? PaidAt { get; set; }

    /// <summary>The operation said it was paid, and the gateway did not say so yet.</summary>
    public bool PaidByHand { get; set; }

    /// <summary>Whether the operation lets the company in before the payment (EntryStatus): zero for an order that never asked for it.</summary>
    public int Entry { get; set; }

    /// <summary>Since when the entry stands as it is; null until the company exists or the operation decides.</summary>
    public DateTimeOffset? EntryAt { get; set; }

    /// <summary>When the company it opened was let in for the first time, and its thirty days started; null while it never came in. It never changes.</summary>
    public DateTimeOffset? LetInAt { get; set; }

    /// <summary>The company it opened, or the one it renews. No foreign key: the sale outlives the company.</summary>
    public Guid? OpenedCompanyId { get; set; }

    /// <summary>The company that bought another SIPAT from its panel; null for a purchase that opens a new one.</summary>
    public Guid? RenewsCompanyId { get; set; }

    /// <summary>The partner whose manager bought it from the partner's panel: the company it opens is that partner's. No foreign key.</summary>
    public Guid? PartnerId { get; set; }

    /// <summary>What the renewed company had before the renewal reopened it, to give back; all null until it did.</summary>
    public DateOnly? PreviousAccessUntil { get; set; }

    /// <summary>The plan before the renewal, as the companies keep theirs; null until the renewal reopened the company.</summary>
    public int? PreviousPlan { get; set; }

    /// <summary>The limit of people before the renewal, null meaning none as in the companies; read only once <see cref="PreviousPlan"/> is there.</summary>
    public int? PreviousPeople { get; set; }

    /// <summary>The last open day the renewal gave its company: undoing it gives back everything only while the company still has it.</summary>
    public DateOnly? RenewedAccessUntil { get; set; }
}
