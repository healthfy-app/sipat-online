using Microsoft.EntityFrameworkCore;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Infrastructure.Persistence;
using SipatOnline.Infrastructure.Persistence.Tenancy;
using SipatOnline.IntegrationTests.Support;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Mail;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Domain.Orders;
using SipatOnline.Tenancy.Domain.Quotes;
using SipatOnline.Tenancy.Infrastructure.Persistence;

namespace SipatOnline.IntegrationTests.Tenancy.Companies;

/// <summary>
/// The operation's lists on a real database. What each order is, the application says; which ones a list brings, the database
/// chooses. Here there is an order of every kind there can be, and the two have to agree.
/// </summary>
public sealed class OperationListsTests
{
    private static readonly DateTimeOffset Now = new(2027, 1, 10, 15, 0, 0, TimeSpan.Zero);

    private static readonly DateOnly Today = new(2027, 1, 10);

    private static readonly PageRequest Everything = new(0, 10_000);

    [DockerFact]
    public async Task The_database_chooses_the_orders_as_the_application_tells_them_apart()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var (client, demo) = (Company("aurora", isDemo: false), Company("vitrine", isDemo: true));
        db.Tenants.AddRange(client, demo);
        db.SiteOrders.AddRange(EveryKind(client.Id, demo.Id));
        await db.SaveChangesAsync();
        var (store, entries) = (new EfSiteOrderStore(db), new EfSiteEntryStore(db));

        // the sales: every order but the ones of a demonstration, and those of a year by the day the finance counts them on
        var orders = (await store.PageAsync(new SiteOrderFilter(), Everything, CancellationToken.None)).Items;
        Assert.Equal(await db.SiteOrders.CountAsync(item => item.OpenedCompanyId == null || item.OpenedCompanyId == client.Id), orders.Count);
        foreach (var year in new[] { 2025, 2026, 2027 })
        {
            Same(orders.Where(order => (order.IsOwed ? order.DueOn!.Value : Brasilia.DateOf(order.PaidAt ?? order.CreatedAt)).Year == year),
                await store.PageAsync(new SiteOrderFilter(Year: year), Everything, CancellationToken.None));
        }

        Same(orders.Where(order => order.Status == SiteOrderStatus.Refunded), await store.PageAsync(new SiteOrderFilter(Status: SiteOrderStatus.Refunded), Everything, CancellationToken.None));

        // Pendentes: each list, the numbers of the top and the number in the menu
        var waiting = orders.Where(order => order.Entry != EntryStatus.None).ToList();
        EntryPlace PlaceOf(SiteOrder order) => Tally(order).Place;
        Same(waiting.Where(order => PlaceOf(order) is EntryPlace.Deciding or EntryPlace.Owing), await Entries(EntryGroup.Pending));
        Same(waiting.Where(order => PlaceOf(order) == EntryPlace.Settled), await Entries(EntryGroup.Settled));
        Same(waiting.Where(order => PlaceOf(order) == EntryPlace.Closed), await Entries(EntryGroup.Closed));
        Same(waiting, await Entries(null));
        var (one, all) = (waiting.Select(Tally).ToList(), await entries.TallyAsync(null, Today, CancellationToken.None));
        Assert.Equal(EntryCounts.Of(one), EntryCounts.Of(all));
        Assert.Equal(EntryNumbers.Of(one), EntryNumbers.Of(all));
        Assert.Equal(EntryNumbers.Of(one).Ready, await entries.CountWaitingAsync(CancellationToken.None));
        foreach (var figure in Enum.GetValues<EntryFigure>())
            Same(waiting.Where(order => Tally(order).Figure == figure), await entries.PageAsync(new EntryFilter(EntryGroup.Pending, Figure: figure), Everything, Today, CancellationToken.None));

        // a page after the other brings each one once
        var pending = (await Entries(EntryGroup.Pending)).Items;
        var turned = new List<Guid>();
        for (var offset = 0; offset < pending.Count; offset += PageRequest.MaximumLimit)
            turned.AddRange((await entries.PageAsync(new EntryFilter(EntryGroup.Pending), new PageRequest(offset, PageRequest.MaximumLimit), Today, CancellationToken.None)).Items.Select(order => order.Id));
        Assert.Equal(pending.Select(order => order.Id), turned);

        // the ones to decide about before the ones that only owe; of the first, who is at the door before who has not created the
        // password, and of the others the late ones before the rest, by the day of the boleto
        Assert.Equal(pending.Select(TurnOf).Order(), pending.Select(TurnOf));

        Task<Page<SiteOrder>> Entries(EntryGroup? group) => entries.PageAsync(new EntryFilter(group), Everything, Today, CancellationToken.None);
        (EntryPlace, bool, DateOnly, DateTimeOffset) TurnOf(SiteOrder order) => PlaceOf(order) == EntryPlace.Owing
            ? (EntryPlace.Owing, !Tally(order).IsOverdue, order.Charge?.Boleto?.DueOn ?? DateOnly.MaxValue, order.EntryAt ?? order.CreatedAt)
            : (PlaceOf(order), !Tally(order).IsReady, default, order.EntryAt ?? order.CreatedAt);
    }

    [DockerFact]
    public async Task An_order_is_found_without_its_accents_by_its_number_and_by_the_digits_of_its_cnpj()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var (furniture, works) = (Order(company: "Aurora Móveis", cnpj: "98765432000198"), Order(company: "Boreal (Construção) 100%", cnpj: "11222333000181"));
        db.SiteOrders.AddRange(furniture, works);
        await db.SaveChangesAsync();
        var store = new EfSiteOrderStore(db);
        var number = (await store.FindAsync(works.Id, CancellationToken.None))!.Number;

        foreach (var typed in new[] { "aurora moveis", "MÓVEIS", "98.765.432/0001-98", " 98765432 " }) Assert.Equal([furniture.Id], await Found(typed));
        foreach (var typed in new[] { "(construcao)", "100%", number, number[^8..].ToLowerInvariant() }) Assert.Equal([works.Id], await Found(typed));
        Assert.Equal(2, (await Found("compras@example.com")).Count);
        Assert.Empty(await Found("a.rora"));

        async Task<List<Guid>> Found(string typed) =>
            [.. (await store.PageAsync(new SiteOrderFilter(typed), new PageRequest(0, 100), CancellationToken.None)).Items.Select(order => order.Id)];
    }

    [DockerFact]
    public async Task A_quote_whose_e_mail_the_mail_server_refused_to_the_last_try_says_it_did_not_leave()
    {
        await using var postgres = await TestDatabase.CreateAsync();
        await using var db = ContextOf(postgres);
        var (sent, waiting, givenUp, held, downloaded) = (Quote(5, QuoteRequestRules.EmailDelivery), Quote(4, QuoteRequestRules.EmailDelivery),
            Quote(3, QuoteRequestRules.EmailDelivery), Quote(2, QuoteRequestRules.HeldDelivery), Quote(1, "pdf"));
        db.QuoteRequests.AddRange(sent, waiting, givenUp, held, downloaded);
        db.SiteMails.AddRange(
            Mail(SiteMailKind.QuoteSent, sent, sentAt: Now), Mail(SiteMailKind.QuoteSent, waiting, dueAt: Now), Mail(SiteMailKind.QuoteSent, givenUp),
            // the notice to the operation given up says nothing of the e-mail to who asked
            Mail(SiteMailKind.QuoteRequested, sent), Mail(SiteMailKind.QuoteRequested, downloaded));
        await db.SaveChangesAsync();

        var store = new EfQuoteRequestStore(db);
        var listed = await store.PageAsync(null, null, new PageRequest(0, 10), ReadQuoteRequestPageQuery.Newest, CancellationToken.None);
        var recent = await store.PageAsync(null, givenUp.RequestedAt, new PageRequest(0, 10), ReadQuoteRequestPageQuery.Newest, CancellationToken.None);

        Assert.Equal(
            [(sent.Id, "email"), (waiting.Id, "email"), (givenUp.Id, "email-held"), (held.Id, "email-held"), (downloaded.Id, "pdf")],
            listed.Items.Select(quote => (quote.Id, quote.Delivery)));
        // the list of the last days is as long as its number says
        Assert.Equal([sent.Id, waiting.Id, givenUp.Id], recent.Items.Select(quote => quote.Id));
        Assert.Equal(new QuoteTotals(All: 5, Recent: recent.TotalCount, People: 250), await store.TotalsAsync(null, givenUp.RequestedAt, CancellationToken.None));

        QuoteRequestEntity Quote(int daysAgoFromLast, string delivery) => new()
        {
            Id = Guid.NewGuid(),
            RequestedAt = Now.AddDays(daysAgoFromLast),
            Name = "Quem Pediu",
            Email = "compras@example.com",
            People = 50,
            Value = 325.50m,
            Number = $"ORC-{daysAgoFromLast}",
            Delivery = delivery,
            Origin = "planos",
        };

        SiteMailEntity Mail(SiteMailKind kind, QuoteRequestEntity quote, DateTimeOffset? sentAt = null, DateTimeOffset? dueAt = null) =>
            new() { Id = Guid.NewGuid(), Kind = (int)kind, Reference = quote.Id, CreatedAt = Now, SentAt = sentAt, DueAt = dueAt };
    }

    private static PlatformDbContext ContextOf(TestDatabase postgres) =>
        new(new DbContextOptionsBuilder<PlatformDbContext>().UseNpgsql(postgres.ConnectionString).Options);

    private static void Same(IEnumerable<SiteOrder> expected, Page<SiteOrder> page)
    {
        Assert.Equal(expected.Select(order => order.Id).Order(), page.Items.Select(order => order.Id).Order());
        Assert.Equal(page.Items.Count, page.TotalCount);
    }

    /// <summary>The order by itself, as the application reads it.</summary>
    private static EntryTally Tally(SiteOrder order) =>
        new(order.Entry, order.Status, order.CompanyId is not null, order.IsPaidAfterBlocked, order.DueOn < Today, 1, order.Value);

    private static TenantEntity Company(string key, bool isDemo) => new()
    {
        Id = Guid.NewGuid(),
        Key = key,
        Name = key,
        PrimaryColor = "#123456",
        SecondaryColor = "#654321",
        CreatedAt = Now,
        IsActive = true,
        IsDemo = isDemo,
    };

    /// <summary>
    /// An order of each entry and each status, without a company, of a client and of a demonstration, paid before the operation
    /// moved its entry, after it or never, with its boleto late, in time or without one, made in the last hours of 2026 in
    /// Brasília or today.
    /// </summary>
    private static IEnumerable<SiteOrderEntity> EveryKind(Guid client, Guid demo) =>
        from entry in Enum.GetValues<EntryStatus>()
        from status in Enum.GetValues<SiteOrderStatus>()
        from company in new Guid?[] { null, client, demo }
        from paidAt in new DateTimeOffset?[] { null, Now.AddDays(-6), Now.AddDays(-4) }
        from dueOn in new DateOnly?[] { null, new(2026, 12, 31), new(2027, 1, 12) }
        from createdAt in new[] { new DateTimeOffset(2027, 1, 1, 2, 0, 0, TimeSpan.Zero), Now }
        // one that waits for its payment has no day of it
        where status != SiteOrderStatus.Pending || paidAt is null
        select Order(entry, status, company, paidAt, dueOn, createdAt);

    private static SiteOrderEntity Order(EntryStatus entry = EntryStatus.None, SiteOrderStatus status = SiteOrderStatus.Pending, Guid? companyId = null,
        DateTimeOffset? paidAt = null, DateOnly? dueOn = null, DateTimeOffset? createdAt = null, string company = "Aurora", string cnpj = "98765432000198") => new()
        {
            Id = Guid.NewGuid(),
            CreatedAt = createdAt ?? Now,
            Status = (int)status,
            Plan = 1,
            People = 50,
            Value = 325.50m,
            Cnpj = cnpj,
            Company = company,
            Key = "portal",
            Name = "Quem Comprou",
            Email = "compras@example.com",
            Phone = "11999990000",
            Method = (int)(dueOn is null ? PaymentMethod.Pix : PaymentMethod.Boleto),
            ChargeId = dueOn is null ? null : "cobranca",
            BoletoLine = dueOn is null ? null : "linha",
            BoletoDueOn = dueOn,
            PaidAt = paidAt,
            Entry = (int)entry,
            EntryAt = entry == EntryStatus.None ? null : Now.AddDays(-5),
            OpenedCompanyId = companyId,
        };
}
