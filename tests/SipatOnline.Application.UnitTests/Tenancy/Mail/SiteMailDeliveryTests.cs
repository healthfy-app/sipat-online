using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Tenancy.Application.Mail;

namespace SipatOnline.Application.UnitTests.Tenancy.Mail;

/// <summary>The queue of the site's e-mails: each one leaves once, a failure is tried again with patience, and none blocks another.</summary>
public sealed class SiteMailDeliveryTests
{
    private static readonly DeliverSiteMailsCommand Rules = new(Batch: 10, Attempts: 4, Hold: TimeSpan.FromMinutes(5), FirstRetry: TimeSpan.FromMinutes(1),
        LongestRetry: TimeSpan.FromMinutes(3), Shelf: TimeSpan.FromDays(3));

    private readonly SteppedClock clock = new(CompanyScene.Now);
    private readonly FakeMailPost post = new();
    private readonly Writer paid = new(SiteMailKind.OrderPaid);
    private readonly Writer sold = new(SiteMailKind.OrderSold);
    private readonly Guid order = Guid.CreateVersion7();
    private readonly FakeSiteMailOutbox outbox;

    public SiteMailDeliveryTests() => outbox = new FakeSiteMailOutbox([], clock);

    [Fact]
    public async Task An_e_mail_that_is_due_leaves_once_with_its_id()
    {
        await Ask(SiteMailKind.OrderPaid);

        Assert.Equal(new SiteMailRound(1, 0), await Round());
        Assert.Equal(new SiteMailRound(0, 0), await Round());
        Assert.Equal(outbox.Rows[0].Id, Assert.Single(post.Sent).Id);
        Assert.Equal((clock.Now, null), ((DateTimeOffset?)outbox.Rows[0].SentAt, outbox.Rows[0].DueAt));
    }

    [Fact]
    public async Task The_same_e_mail_asked_twice_is_one_e_mail()
    {
        await Ask(SiteMailKind.OrderPaid);
        await Ask(SiteMailKind.OrderPaid);

        Assert.Equal(new SiteMailRound(1, 0), await Round());
        Assert.Single(post.Sent);
    }

    [Fact]
    public async Task An_e_mail_asked_to_wait_leaves_only_after_the_wait()
    {
        await outbox.AddAsync(SiteMailKind.OrderPaid, order, TimeSpan.FromMinutes(12), CancellationToken.None);
        Assert.Equal(new SiteMailRound(0, 0), await Round());

        clock.Now += TimeSpan.FromMinutes(12);
        Assert.Equal(new SiteMailRound(1, 0), await Round());
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Asked_for_again_while_it_was_leaving_an_e_mail_leaves_again_at_once(bool refused)
    {
        await Ask(SiteMailKind.OrderPaid);
        if (refused) post.Failure = new MailPostException("server away");
        // the buyer issues another boleto, or the operation opens the door, while the server still has the first
        post.Meanwhile = () =>
        {
            clock.Now += TimeSpan.FromSeconds(5);
            return outbox.AgainAsync(SiteMailKind.OrderPaid, order, TimeSpan.Zero, CancellationToken.None);
        };
        Assert.Equal(refused ? new SiteMailRound(0, 1) : new SiteMailRound(1, 0), await Round());

        post.Failure = null;
        Assert.Equal(new SiteMailRound(1, 0), await Round());
        Assert.Equal(new SiteMailRound(0, 0), await Round());
    }

    [Fact]
    public async Task A_failure_waits_longer_each_time_and_is_given_up_after_the_last_try()
    {
        post.Failure = new MailPostException("server away");
        await Ask(SiteMailKind.OrderPaid);

        var waits = new List<TimeSpan?>();
        for (var attempt = 1; attempt <= Rules.Attempts; attempt++)
        {
            Assert.Equal(new SiteMailRound(0, 1), await Round());
            waits.Add(outbox.Rows[0].DueAt - clock.Now);
            clock.Now = outbox.Rows[0].DueAt ?? clock.Now;
        }

        Assert.Equal(new TimeSpan?[] { TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(2), TimeSpan.FromMinutes(3), null }, waits);
        Assert.Equal("o servidor de e-mail não aceitou: server away", outbox.Rows[0].LastError);
        Assert.Equal(new SiteMailRound(0, 0), await Round());
        Assert.Empty(post.Sent);
    }

    [Fact]
    public async Task An_e_mail_that_cannot_be_written_does_not_hold_the_others()
    {
        paid.Failure = new InvalidOperationException("the order is unreadable");
        await Ask(SiteMailKind.OrderPaid);
        await Ask(SiteMailKind.OrderSold);

        var round = await Round();

        Assert.Equal((1, 1), (round.Sent, round.Failed));
        Assert.Equal(sold.Letter, Assert.Single(post.Sent).Letter);
        // whoever looks at the queue reads that it is ours; the error itself goes whole to the log
        Assert.Equal("não foi possível escrever o e-mail; o erro está no registro do servidor", outbox.Rows[0].LastError);
        Assert.Equal((SiteMailKind.OrderPaid, paid.Failure), (Assert.Single(round.Broken).Kind, round.Broken[0].Error));
    }

    [Fact]
    public async Task An_e_mail_that_waited_too_long_is_dropped_instead_of_sent_late()
    {
        await Ask(SiteMailKind.OrderPaid);
        clock.Now += Rules.Shelf + TimeSpan.FromMinutes(1);

        Assert.Equal(new SiteMailRound(0, 0), await Round());
        Assert.Equal((null, "esperou demais: o que dizia não é mais novidade"), (outbox.Rows[0].DueAt, outbox.Rows[0].LastError));
        Assert.Empty(post.Sent);
    }

    [Fact]
    public async Task An_e_mail_with_nothing_left_to_say_is_dropped()
    {
        paid.Letter = null;
        await Ask(SiteMailKind.OrderPaid);

        Assert.Equal(new SiteMailRound(0, 0), await Round());
        Assert.Equal((null, "não tem mais o que dizer"), (outbox.Rows[0].DueAt, outbox.Rows[0].LastError));
        Assert.Empty(post.Sent);
    }

    [Fact]
    public async Task With_the_mail_server_off_the_e_mails_wait_untouched()
    {
        post.IsOn = false;
        await Ask(SiteMailKind.OrderPaid);

        Assert.Equal(new SiteMailRound(0, 0), await Round());
        Assert.Equal(0, outbox.Rows[0].Attempts);

        post.IsOn = true;
        Assert.Equal(new SiteMailRound(1, 0), await Round());
    }

    private Task Ask(SiteMailKind kind) => outbox.AddAsync(kind, order, TimeSpan.Zero, CancellationToken.None);

    private async Task<SiteMailRound> Round() =>
        (await new DeliverSiteMails(outbox, [paid, sold], post, clock).HandleAsync(Rules, CancellationToken.None)).Value;

    private sealed class Writer(SiteMailKind kind) : ISiteMailWriter
    {
        public SiteMailKind Kind => kind;

        public MailLetter? Letter { get; set; } = new("ana@boasafra.com.br", "contato@sipat.test", null, kind.ToString(), new MailContent("", "", "", "", []));

        public Exception? Failure { get; set; }

        public Task<MailLetter?> WriteAsync(Guid reference, CancellationToken cancellationToken) =>
            Failure is null ? Task.FromResult(Letter) : Task.FromException<MailLetter?>(Failure);
    }
}
