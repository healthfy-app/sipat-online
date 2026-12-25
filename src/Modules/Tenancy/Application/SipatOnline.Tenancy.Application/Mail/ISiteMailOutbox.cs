namespace SipatOnline.Tenancy.Application.Mail;

/// <summary>
/// The e-mails that still have to leave, kept in the database. Asked in the same transaction as the fact they tell, none is
/// lost in a restart and none leaves for something that did not happen. The same e-mail asked twice is one e-mail.
/// </summary>
public interface ISiteMailOutbox
{
    /// <summary>Asks for an e-mail, due after a wait (none, for most). Asked again for the same subject, it is still one e-mail.</summary>
    Task AddAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken);

    /// <summary>
    /// Asks for an e-mail whose subject changed, as a second boleto of the same order: sent before or not, it leaves, once, after
    /// the wait.
    /// </summary>
    Task AgainAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken);

    /// <summary>Takes the ones that are due, each held until <paramref name="heldUntil"/>: two servers never take the same one, and one that dies gives it back.</summary>
    Task<IReadOnlyList<SiteMail>> TakeDueAsync(DateTimeOffset now, DateTimeOffset heldUntil, int take, CancellationToken cancellationToken);

    /// <summary>Marks one that was taken as gone. Asked for again while it left, the new one goes on waiting for its turn: what left is from before.</summary>
    Task MarkSentAsync(SiteMail mail, DateTimeOffset at, CancellationToken cancellationToken);

    /// <summary>
    /// Another try of one that was taken, at <paramref name="until"/>, or none ever when it is null; the reason is kept for
    /// whoever looks. One asked for again meanwhile keeps its own time, as in <see cref="MarkSentAsync"/>.
    /// </summary>
    Task PutOffAsync(SiteMail mail, DateTimeOffset? until, string reason, CancellationToken cancellationToken);
}
