using Microsoft.EntityFrameworkCore;
using SipatOnline.Infrastructure.Persistence;

namespace SipatOnline.Tenancy.Infrastructure.Persistence;

/// <summary>
/// The changes of a company's last open day that are only in the audit, copied to the history the operation's pages read. The
/// versions before the history wrote nothing but the audit's text ("old→new · where it came from"), and one of them may still
/// write: it answers while a deploy brings the database up to date, and again when a deploy goes back. So this runs before
/// every version goes up, and copies what the history does not have: a change and its audit line are of the same instant. A
/// line that is not one of those texts is left behind, and the audit keeps them all.
/// </summary>
public sealed class AccessChangesFromAuditSeed(PlatformDbContext db) : IDatabaseSeed
{
    // the mark of a reopening is taken off the end first, and what is left is cut in the two days and the note; a day that no
    // calendar has leaves the line behind instead of stopping the deploy. No braces: EF reads them as the place of a parameter
    private const string Copy = """
        with marked as (
            select "Id", "TenantId", "ActorId", "OccurredAt",
                   "Detail" like '% · reabertura' as reopening,
                   regexp_replace("Detail", ' · reabertura$', '') as told
            from audit."AuditEntries"
            where "Action" = 'tenant.access_until' and "TenantId" is not null and "Detail" is not null
        ),
        cut as (
            select "Id", "TenantId", "ActorId", "OccurredAt", reopening,
                   regexp_match(told, '^(sem prazo|\d\d\d\d-\d\d-\d\d)→(sem prazo|\d\d\d\d-\d\d-\d\d)(?: · (.+))?$') as parts
            from marked
        ),
        lines as (
            select "Id", "TenantId", "ActorId", "OccurredAt", reopening,
                   nullif(parts[1], 'sem prazo') as had, nullif(parts[2], 'sem prazo') as got, parts[3] as note
            from cut
            where parts is not null
        )
        insert into tenancy."CompanyAccessChanges"
            ("Id", "TenantId", "PreviousUntil", "NewUntil", "ChangedAt", "ActorId", "Origin", "Reason", "IsReopening")
        select lines."Id", lines."TenantId", lines.had::date, lines.got::date, lines."OccurredAt", lines."ActorId",
               coalesce(origins.number, 0),
               case when origins.number is null then left(lines.note, 200) end,
               lines.reopening
        from lines
        join tenancy."Tenants" as companies on companies."Id" = lines."TenantId"
        left join (values
            ('compra', 1),
            ('renovação', 2),
            ('renovação desfeita', 3),
            ('renovação desfeita (só os dias desta renovação)', 4)) as origins (words, number)
            on origins.words = lines.note and not lines.reopening
        where (lines.had is null or pg_input_is_valid(lines.had, 'date'))
          and (lines.got is null or pg_input_is_valid(lines.got, 'date'))
          and not exists (
              select 1 from tenancy."CompanyAccessChanges" as kept
              where kept."TenantId" = lines."TenantId" and kept."ChangedAt" = lines."OccurredAt");
        """;

    public Task SeedAsync(CancellationToken cancellationToken) => db.Database.ExecuteSqlRawAsync(Copy, cancellationToken);
}
