using SipatOnline.BuildingBlocks.Application;

namespace SipatOnline.Tenancy.Application.Quotes;

/// <summary>A page of the quotes, and what the screen says of all of them.</summary>
public sealed record QuoteRequestPage(Page<QuoteRequest> Requests, QuoteTotals Totals);
