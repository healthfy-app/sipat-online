using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>The operation reads who asked for a quote on the site, a page at a time.</summary>
public sealed class ReadQuoteRequestPage(ICurrentActor actor, ITenantContext tenantContext, IQuoteRequestStore store, TimeProvider clock)
    : IUseCase<ReadQuoteRequestPageQuery, QuoteRequestPage>
{
    /// <summary>What the screen calls "nos últimos 7 dias".</summary>
    private const int RecentDays = 7;

    public async Task<Result<QuoteRequestPage>> HandleAsync(ReadQuoteRequestPageQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext)) return TenancyErrors.QuotesForbidden;
        if (!query.Page.IsValid || ReadQuoteRequestPageQuery.Newest.Or(query.Sort, query.Descending) is not { } order) return TenancyErrors.PageInvalid;

        // the number and the list it opens go by the same moment
        var recent = clock.GetUtcNow().AddDays(-RecentDays);
        var found = await store.PageAsync(query.Search, query.Recent ? recent : null, query.Page, order, cancellationToken);
        var totals = await store.TotalsAsync(query.Search, recent, cancellationToken);
        return Result<QuoteRequestPage>.Success(new QuoteRequestPage(found, totals));
    }
}
