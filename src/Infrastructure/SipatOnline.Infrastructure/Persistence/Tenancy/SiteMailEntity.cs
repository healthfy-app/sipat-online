namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>
/// An e-mail of the public site, waiting to leave or already gone. It belongs to no company: it is about an order or a
/// quote. One per kind and subject, by a unique index, which is what makes asking for the same e-mail twice harmless.
/// </summary>
public sealed class SiteMailEntity
{
    public const int ErrorLength = 500;

    public Guid Id { get; set; }

    /// <summary>Which e-mail, as the Tenancy module numbers them (SiteMailKind).</summary>
    public int Kind { get; set; }

    /// <summary>The order or the quote it is about.</summary>
    public Guid Reference { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When it is to be tried next; null once it left, or once it was given up.</summary>
    public DateTimeOffset? DueAt { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    /// <summary>Why the last try failed, or why it was given up.</summary>
    public string? LastError { get; set; }
}
