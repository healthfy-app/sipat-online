using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.Application.UnitTests.Tenancy.Fakes.Orders;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Entries;
using SipatOnline.Tenancy.Domain.Orders;

namespace SipatOnline.Application.UnitTests.Tenancy.Entries;

/// <summary>The operation's list of who did not wait for the payment, a page at a time, with the numbers of all of them.</summary>
public sealed class EntryPageTests
{
    [Fact]
    public async Task Only_the_operation_reads_a_page_and_a_page_too_long_is_refused()
    {
        var administrator = await BoletoScene.WaitingAsync(FakeCurrentActor.Administrator);
        Refused.With(await administrator.PageAsync(new EntryFilter()), "entry.forbidden", ErrorKind.Forbidden);

        var scene = await BoletoScene.WaitingAsync();
        Refused.With(await scene.PageAsync(new EntryFilter(), limit: 101), "tenancy.page.invalid", ErrorKind.Validation);
        Refused.With(await scene.PageAsync(new EntryFilter(), offset: -1), "tenancy.page.invalid", ErrorKind.Validation);
    }

    [Fact]
    public async Task A_page_brings_what_was_asked_the_counts_of_the_search_and_the_numbers_of_all()
    {
        var scene = await BoletoScene.WaitingAsync();
        await scene.MoveAsync("Allowed");
        var filter = new EntryFilter(EntryGroup.Pending, "ninguém com este nome", Guid.NewGuid());

        var page = (await scene.PageAsync(filter, limit: 1)).Value;

        Assert.Equal(filter, scene.Entries.Asked);
        Assert.Equal((0, 1, 1), (page.Lines.Offset, page.Lines.Limit, page.Lines.TotalCount));
        Assert.Equal(scene.Order.Id, Assert.Single(page.Lines.Items).Order.Id);
        Assert.Equal(new EntryCounts(0, 0, 0, 0), page.Counts);
        Assert.Equal(new EntryNumbers(0, 0, 0, new EntryAmount(1, scene.Order.Value), new EntryAmount(0, 0m)), page.Numbers);
        Assert.Equal(new EntryCounts(0, 1, 0, 0), (await scene.PageAsync(filter with { Search = " " })).Value.Counts);
    }

    /// <summary>Where each entry is on the screen, and what it adds to the numbers of the top.</summary>
    [Fact]
    public void Each_entry_is_in_one_place_and_only_who_has_the_portal_owes()
    {
        EntryTally[] tallies =
        [
            // at the door: with the password created, without it, and paid while it waits
            new(EntryStatus.Waiting, SiteOrderStatus.Pending, HasCompany: true, false, false, 2, 200m),
            new(EntryStatus.Waiting, SiteOrderStatus.Pending, HasCompany: false, false, IsOverdue: true, 3, 300m),
            new(EntryStatus.Waiting, SiteOrderStatus.Active, HasCompany: true, false, false, 1, 100m),
            // kept out: one paid afterwards is to decide about again
            new(EntryStatus.Blocked, SiteOrderStatus.Active, HasCompany: true, IsPaidAfterBlocked: true, false, 1, 100m),
            new(EntryStatus.Blocked, SiteOrderStatus.Pending, HasCompany: true, false, IsOverdue: true, 4, 400m),
            // let in: owing in time, late, without a portal yet, paid, and with the money given back
            new(EntryStatus.Allowed, SiteOrderStatus.Pending, HasCompany: true, false, false, 5, 500m),
            new(EntryStatus.Allowed, SiteOrderStatus.Pending, HasCompany: true, false, IsOverdue: true, 6, 600m),
            new(EntryStatus.Allowed, SiteOrderStatus.Pending, HasCompany: false, false, false, 7, 700m),
            new(EntryStatus.Allowed, SiteOrderStatus.Active, HasCompany: true, false, false, 8, 800m),
            new(EntryStatus.Allowed, SiteOrderStatus.Refunded, HasCompany: true, false, false, 9, 900m),
        ];

        Assert.Equal(new EntryCounts(Deciding: 7, Owing: 18, Settled: 8, Closed: 13), EntryCounts.Of(tallies));
        Assert.Equal(new EntryNumbers(Ready: 4, Unready: 3, Settled: 8, Due: new EntryAmount(5, 500m), Late: new EntryAmount(6, 600m)), EntryNumbers.Of(tallies));
        // the number each is listed under; who has no password yet, or no portal, is only in the list of all the pending ones
        Assert.Equal([EntryFigure.Ready, null, EntryFigure.Ready, EntryFigure.Ready, null, EntryFigure.Due, EntryFigure.Late, null, null, null], tallies.Select(tally => tally.Figure));
    }

    [Fact]
    public async Task The_sales_and_the_quotes_refuse_a_page_too_long_and_who_is_not_the_operation()
    {
        var clock = new FixedClock(CompanyScene.Now);
        Refused.With(await Sales(FakeCurrentActor.Administrator, PageRequest.MaximumLimit), "order.list.forbidden", ErrorKind.Forbidden);
        Refused.With(await Sales(FakeCurrentActor.Operator, 500), "tenancy.page.invalid", ErrorKind.Validation);
        Refused.With(await Quotes(FakeCurrentActor.Administrator, PageRequest.MaximumLimit), "quote.list.forbidden", ErrorKind.Forbidden);
        Refused.With(await Quotes(FakeCurrentActor.Operator, 500), "tenancy.page.invalid", ErrorKind.Validation);

        Task<Result<Page<EntryLine>>> Sales(FakeCurrentActor actor, int limit) =>
            new ReadSiteOrderPage(actor, new FakeTenantContext(null), new FakeSiteOrderStore(), new EntryLines(new FakeKnownCompanies(), clock))
                .HandleAsync(new ReadSiteOrderPageQuery(new SiteOrderFilter(), new PageRequest(0, limit)), CancellationToken.None);

        Task<Result<QuoteRequestPage>> Quotes(FakeCurrentActor actor, int limit) =>
            new ReadQuoteRequestPage(actor, new FakeTenantContext(null), new FakeQuoteRequestStore(), clock)
                .HandleAsync(new ReadQuoteRequestPageQuery(null, new PageRequest(0, limit)), CancellationToken.None);
    }
}
