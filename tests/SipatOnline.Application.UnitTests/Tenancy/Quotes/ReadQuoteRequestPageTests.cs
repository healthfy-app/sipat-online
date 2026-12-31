using SipatOnline.Application.UnitTests.Tenancy.Fakes;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain.Plans;
using SipatOnline.Tenancy.Application.Quotes;
using SipatOnline.Tenancy.Domain.Quotes;

namespace SipatOnline.Application.UnitTests.Tenancy.Quotes;

public sealed class ReadQuoteRequestPageTests
{
    [Fact]
    public async Task The_quotes_of_the_last_days_are_listed_alone_and_the_numbers_stay_those_of_all_of_them()
    {
        var store = new FakeQuoteRequestStore();
        var (older, first, last) = (Quote(daysAgo: 8, people: 100), Quote(daysAgo: 7, people: 200), Quote(daysAgo: 0, people: 50));
        foreach (var quote in new[] { older, first, last }) await store.AddAsync(quote, CancellationToken.None);
        var numbers = new QuoteTotals(All: 3, Recent: 2, People: 350);

        var (every, recent) = (await Read(recent: false), await Read(recent: true));

        Assert.Equal((numbers, 3), (every.Totals, every.Requests.TotalCount));
        Assert.Equal((numbers, numbers.Recent), (recent.Totals, recent.Requests.TotalCount));
        Assert.Equal([last.Id, first.Id], recent.Requests.Items.Select(quote => quote.Id));

        async Task<QuoteRequestPage> Read(bool recent) =>
            (await new ReadQuoteRequestPage(FakeCurrentActor.Operator, new FakeTenantContext(null), store, new FixedClock(CompanyScene.Now))
                .HandleAsync(new ReadQuoteRequestPageQuery(null, new PageRequest(0, 100), Recent: recent), CancellationToken.None)).Value;
    }

    private static QuoteRequest Quote(int daysAgo, int people) => new(Guid.NewGuid(), CompanyScene.Now.AddDays(-daysAgo), "Ana Lima", "ana@empresa.test", null, null,
        CompanyPlan.Ouro, people, 100m, $"ORC-{daysAgo}", "pdf", "planos");
}
