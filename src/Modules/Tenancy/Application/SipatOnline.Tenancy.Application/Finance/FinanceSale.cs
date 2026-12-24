using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>One sale in a company's line: the site's carry the order's number, the ones by hand may carry a note.</summary>
public sealed record FinanceSale(
    Guid Id,
    FinanceSaleOrigin Origin,
    DateOnly Day,
    decimal Value,
    int People,
    bool Received,
    string? Note,
    string? Number);
