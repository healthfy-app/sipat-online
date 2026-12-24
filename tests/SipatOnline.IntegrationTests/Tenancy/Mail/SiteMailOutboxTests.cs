using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.IntegrationTests.Tenancy.Mail;

/// <summary>
/// The queue of the site's e-mails against PostgreSQL itself: the statements that keep one row per e-mail, take the ones
/// that are due, hold them and give them back are the database's to prove. The mail server is off here, so the worker
/// takes nothing while the test does.
/// </summary>
public sealed class SiteMailOutboxTests
{
    private const int Batch = 10;
    private static readonly TimeSpan Hold = TimeSpan.FromMinutes(5);

    [DockerFact]
    public async Task An_e_mail_is_one_row_taken_once_held_and_given_back()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var factory = new SipatOnlineApiFactory(postgres.ConnectionString);
        await using (var setup = factory.Services.CreateAsyncScope())
            await setup.ServiceProvider.GetRequiredService<DatabaseInitializer>().InitializeAsync(CancellationToken.None);

        await using var scope = factory.Services.CreateAsyncScope();
        var outbox = scope.ServiceProvider.GetRequiredService<ISiteMailOutbox>();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var order = Guid.CreateVersion7();

        // asked twice it is one e-mail; the welcome of the same order is another, due later
        await outbox.AddAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, CancellationToken.None);
        await outbox.AddAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, CancellationToken.None);
        await outbox.AddAsync(SiteMailKind.PortalOpened, order, TimeSpan.FromHours(1), CancellationToken.None);
        Assert.Equal(2, await db.SiteMails.CountAsync());

        // only the one that is due is taken, and while it is held nobody takes it again
        var now = DateTimeOffset.UtcNow.AddSeconds(1);
        var taken = Assert.Single(await outbox.TakeDueAsync(now, now + Hold, Batch, CancellationToken.None));
        Assert.Equal((SiteMailKind.OrderPaid, order, 1), (taken.Kind, taken.Reference, taken.Attempts));
        Assert.Empty(await outbox.TakeDueAsync(now, now + Hold, Batch, CancellationToken.None));

        // a failure gives it back for another try and keeps the reason, cut to what the column holds
        await outbox.PutOffAsync(taken, now, new string('x', SiteMailEntity.ErrorLength + 100), CancellationToken.None);
        var again = Assert.Single(await outbox.TakeDueAsync(now, now + Hold, Batch, CancellationToken.None));
        Assert.Equal((taken.Id, 2), (again.Id, again.Attempts));
        Assert.Equal(SiteMailEntity.ErrorLength, (await Row(db, taken.Id)).LastError!.Length);

        // sent, it never leaves again: an hour later only the welcome is due
        await outbox.MarkSentAsync(again, now, CancellationToken.None);
        var sent = await Row(db, taken.Id);
        Assert.Equal((true, true, true), (sent.SentAt is not null, sent.DueAt is null, sent.LastError is null));
        var later = now.AddHours(2);
        var welcome = Assert.Single(await outbox.TakeDueAsync(later, later + Hold, Batch, CancellationToken.None));
        Assert.Equal((SiteMailKind.PortalOpened, 1), (welcome.Kind, welcome.Attempts));

        // asked for again while it left, it is still to leave: what is said of the one that left does not touch it
        await outbox.AgainAsync(SiteMailKind.PortalOpened, order, TimeSpan.Zero, CancellationToken.None);
        await outbox.PutOffAsync(welcome, null, "from before", CancellationToken.None);
        await outbox.MarkSentAsync(welcome, later, CancellationToken.None);
        var asked = Assert.Single(await outbox.TakeDueAsync(later, later + Hold, Batch, CancellationToken.None));
        Assert.Equal((welcome.Id, 1), (asked.Id, asked.Attempts));

        // given up, it stays in the table with the reason and is never taken
        await outbox.PutOffAsync(asked, null, "waited too long", CancellationToken.None);
        Assert.Empty(await outbox.TakeDueAsync(later.AddDays(30), later.AddDays(31), Batch, CancellationToken.None));
        Assert.Equal("waited too long", (await Row(db, welcome.Id)).LastError);
    }

    private static Task<SiteMailEntity> Row(PlatformDbContext db, Guid id) =>
        db.SiteMails.AsNoTracking().SingleAsync(mail => mail.Id == id);
}
