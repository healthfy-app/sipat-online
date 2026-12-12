using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Application.Companies;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>The operation reads who asked for a quote on the site: the newest first, up to the last 500.</summary>
public sealed class ListQuoteRequests(ICurrentActor actor, ITenantContext tenantContext, IQuoteRequestStore store)
    : IUseCase<ListQuoteRequestsQuery, IReadOnlyList<QuoteRequest>>
{
    private const int Latest = 500;

    public async Task<Result<IReadOnlyList<QuoteRequest>>> HandleAsync(ListQuoteRequestsQuery query, CancellationToken cancellationToken)
    {
        if (!PlatformOperation.IsAsking(actor, tenantContext))
            return Result<IReadOnlyList<QuoteRequest>>.Failure(TenancyErrors.QuotesForbidden);

        return Result<IReadOnlyList<QuoteRequest>>.Success(await store.LatestAsync(Latest, cancellationToken));
    }
}
