using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Fakes;

/// <summary>
/// The queue of e-mails in memory, with the promises of the real one: one e-mail per kind and subject, and one that is
/// taken is held until the time it was given. Each request is noted in the journal, repeats included.
/// </summary>
internal sealed class FakeSiteMailOutbox(List<string> journal, TimeProvider clock) : ISiteMailOutbox
{
    private readonly List<Row> rows = [];

    public IReadOnlyList<Row> Rows => rows;

    public Task AddAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken)
    {
        journal.Add($"mail:{kind}");
        if (!rows.Any(row => row.Kind == kind && row.Reference == reference))
            rows.Add(new Row(Guid.CreateVersion7(), kind, reference, clock.GetUtcNow()) { DueAt = clock.GetUtcNow() + after });
        return Task.CompletedTask;
    }

    /// <summary>The same row, with its id, as if it had just been asked for.</summary>
    public Task AgainAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken)
    {
        if (rows.Find(row => row.Kind == kind && row.Reference == reference) is not { } asked) return AddAsync(kind, reference, after, cancellationToken);
        journal.Add($"mail:{kind}");
        rows.Remove(asked);
        rows.Add(new Row(asked.Id, kind, reference, clock.GetUtcNow()) { DueAt = clock.GetUtcNow() + after });
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<SiteMail>> TakeDueAsync(DateTimeOffset now, DateTimeOffset heldUntil, int take, CancellationToken cancellationToken)
    {
        var due = rows.Where(row => row.DueAt <= now).OrderBy(row => row.DueAt).Take(take).ToList();
        foreach (var row in due)
        {
            row.DueAt = heldUntil;
            row.Attempts++;
        }

        return Task.FromResult<IReadOnlyList<SiteMail>>([.. due.Select(row => new SiteMail(row.Id, row.Kind, row.Reference, row.CreatedAt, row.Attempts))]);
    }

    public Task MarkSentAsync(SiteMail mail, DateTimeOffset at, CancellationToken cancellationToken)
    {
        if (AsTaken(mail) is { } row) (row.SentAt, row.DueAt, row.LastError) = (at, null, null);
        return Task.CompletedTask;
    }

    public Task PutOffAsync(SiteMail mail, DateTimeOffset? until, string reason, CancellationToken cancellationToken)
    {
        if (AsTaken(mail) is { } row) (row.DueAt, row.LastError) = (until, reason);
        return Task.CompletedTask;
    }

    private Row? AsTaken(SiteMail mail) => rows.Find(row => row.Id == mail.Id && row.CreatedAt == mail.CreatedAt);

    internal sealed class Row(Guid id, SiteMailKind kind, Guid reference, DateTimeOffset createdAt)
    {
        public Guid Id { get; } = id;

        public SiteMailKind Kind { get; } = kind;

        public Guid Reference { get; } = reference;

        public DateTimeOffset CreatedAt { get; } = createdAt;

        public DateTimeOffset? DueAt { get; set; }

        public int Attempts { get; set; }

        public DateTimeOffset? SentAt { get; set; }

        public string? LastError { get; set; }
    }
}
