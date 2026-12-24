namespace SipatOnline.Infrastructure.Persistence.Tenancy;

/// <summary>
/// An e-mail of SIPAT Online, waiting to leave or already gone: of an order or a quote made on the site, to a company of the
/// map or a partner, or to someone who forgot the password. It keeps no company of its own. One per kind and subject, by a
/// unique index, which is what makes asking for the same e-mail twice harmless.
/// </summary>
public sealed class SiteMailEntity
{
    public const int ErrorLength = 500;

    public Guid Id { get; set; }

    /// <summary>Which e-mail, as the Tenancy module numbers them (SiteMailKind).</summary>
    public int Kind { get; set; }

    /// <summary>What it is about: the order, the quote, the letter, the partner or the account, by the kind.</summary>
    public Guid Reference { get; set; }

    public DateTimeOffset CreatedAt { get; set; }

    /// <summary>When it is to be tried next; null once it left, or once it was given up.</summary>
    public DateTimeOffset? DueAt { get; set; }

    public int Attempts { get; set; }

    public DateTimeOffset? SentAt { get; set; }

    /// <summary>Why the last try failed, or why it was given up.</summary>
    public string? LastError { get; set; }
}
