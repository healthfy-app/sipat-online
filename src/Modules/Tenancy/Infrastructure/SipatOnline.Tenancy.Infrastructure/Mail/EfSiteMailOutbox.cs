using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// The queue of e-mails in <c>tenancy."SiteMails"</c>. One e-mail per kind and subject, by a unique index, so asking twice
/// keeps one; and they are taken in one statement that skips the rows another server is taking.
/// </summary>
public sealed class EfSiteMailOutbox(PlatformDbContext db, TimeProvider clock) : ISiteMailOutbox
{
    public async Task AddAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var due = now + after;
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenancy."SiteMails" ("Id", "Kind", "Reference", "CreatedAt", "DueAt", "Attempts")
            VALUES ({Guid.CreateVersion7()}, {(int)kind}, {reference}, {now}, {due}, 0)
            ON CONFLICT ("Kind", "Reference") DO NOTHING
            """, cancellationToken);
    }

    public async Task AgainAsync(SiteMailKind kind, Guid reference, TimeSpan after, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var due = now + after;
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenancy."SiteMails" ("Id", "Kind", "Reference", "CreatedAt", "DueAt", "Attempts")
            VALUES ({Guid.CreateVersion7()}, {(int)kind}, {reference}, {now}, {due}, 0)
            ON CONFLICT ("Kind", "Reference") DO UPDATE
            SET "CreatedAt" = EXCLUDED."CreatedAt", "DueAt" = EXCLUDED."DueAt", "Attempts" = 0, "SentAt" = NULL, "LastError" = NULL
            """, cancellationToken);
    }

    public async Task<IReadOnlyList<SiteMail>> TakeDueAsync(DateTimeOffset now, DateTimeOffset heldUntil, int take, CancellationToken cancellationToken)
    {
        var rows = await db.Database.SqlQuery<Taken>(
                $"""
                WITH due AS MATERIALIZED (
                    SELECT "Id"
                    FROM tenancy."SiteMails"
                    WHERE "DueAt" <= {now}
                    ORDER BY "DueAt"
                    LIMIT {take}
                    FOR UPDATE SKIP LOCKED)
                UPDATE tenancy."SiteMails" AS mail
                SET "DueAt" = {heldUntil}, "Attempts" = mail."Attempts" + 1
                FROM due
                WHERE mail."Id" = due."Id"
                RETURNING mail."Id", mail."Kind", mail."Reference", mail."CreatedAt", mail."Attempts"
                """)
            .ToListAsync(cancellationToken);
        return [.. rows.Select(row => new SiteMail(row.Id, (SiteMailKind)row.Kind, row.Reference, row.CreatedAt, row.Attempts))];
    }

    public Task MarkSentAsync(SiteMail mail, DateTimeOffset at, CancellationToken cancellationToken) =>
        AsTaken(mail).ExecuteUpdateAsync(set => set
            .SetProperty(row => row.SentAt, at)
            .SetProperty(row => row.DueAt, (DateTimeOffset?)null)
            .SetProperty(row => row.LastError, (string?)null), cancellationToken);

    public Task PutOffAsync(SiteMail mail, DateTimeOffset? until, string reason, CancellationToken cancellationToken)
    {
        var kept = reason.Length > SiteMailEntity.ErrorLength ? reason[..SiteMailEntity.ErrorLength] : reason;
        return AsTaken(mail).ExecuteUpdateAsync(set => set
            .SetProperty(row => row.DueAt, until)
            .SetProperty(row => row.LastError, kept), cancellationToken);
    }

    /// <summary>The row of an e-mail while it is still the one that was taken: asked for again, the same row has a new date.</summary>
    private IQueryable<SiteMailEntity> AsTaken(SiteMail mail) => db.SiteMails.Where(row => row.Id == mail.Id && row.CreatedAt == mail.CreatedAt);

    private sealed class Taken
    {
        public Guid Id { get; set; }

        public int Kind { get; set; }

        public Guid Reference { get; set; }

        public DateTimeOffset CreatedAt { get; set; }

        public int Attempts { get; set; }
    }
}
