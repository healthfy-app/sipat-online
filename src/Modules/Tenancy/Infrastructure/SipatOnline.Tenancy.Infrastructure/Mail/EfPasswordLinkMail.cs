using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using SipatOnline.BuildingBlocks.Application.Passwords;
using SipatOnline.Infrastructure.Identity;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Tenancy.Infrastructure.Mail;

/// <summary>
/// Puts the e-mail of a forgotten password in the queue of <c>tenancy."SiteMails"</c>, one per account. Asked again, it
/// leaves again, but not within <see cref="PasswordRecoveryOptions.MailRest"/> of the last ask: the link of the first one is still good.
/// </summary>
public sealed class EfPasswordLinkMail(PlatformDbContext db, TimeProvider clock, IOptions<PasswordRecoveryOptions> options) : IPasswordLinkMail
{
    public async Task AskAsync(Guid userId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        var rested = now - options.Value.MailRest;
        await db.Database.ExecuteSqlAsync(
            $"""
            INSERT INTO tenancy."SiteMails" ("Id", "Kind", "Reference", "CreatedAt", "DueAt", "Attempts")
            VALUES ({Guid.CreateVersion7()}, {(int)SiteMailKind.PasswordReset}, {userId}, {now}, {now}, 0)
            ON CONFLICT ("Kind", "Reference") DO UPDATE
            SET "CreatedAt" = EXCLUDED."CreatedAt", "DueAt" = EXCLUDED."DueAt", "Attempts" = 0, "SentAt" = NULL, "LastError" = NULL
            WHERE tenancy."SiteMails"."CreatedAt" < {rested}
            """, cancellationToken);
    }
}
