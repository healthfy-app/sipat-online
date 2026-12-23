namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>What the operation wrote to a company of its map, a client's or the market's, by e-mail or WhatsApp.</summary>
public sealed class CompanyLetterEntity
{
    public Guid Id { get; set; }

    public DateTimeOffset WrittenAt { get; set; }

    /// <summary>The operator's id.</summary>
    public string WrittenBy { get; set; } = string.Empty;

    /// <summary>The client's id or the id of the company of the market. The letter outlives both, so it is no foreign key.</summary>
    public Guid CompanyId { get; set; }

    public string CompanyName { get; set; } = string.Empty;

    public bool IsClient { get; set; }

    /// <summary>0 is e-mail, 1 is WhatsApp.</summary>
    public int Channel { get; set; }

    public string To { get; set; } = string.Empty;

    public string Subject { get; set; } = string.Empty;

    public string Text { get; set; } = string.Empty;

    /// <summary>The look of the e-mail: 0 is grey, 1 is dark green.</summary>
    public int Look { get; set; }
}
