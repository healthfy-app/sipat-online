namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A sale as the report counts it, whether written by hand or made on the site.</summary>
internal sealed record LedgerEntry(
    Guid Id,
    FinanceSaleOrigin Origin,
    Guid? CompanyId,
    string Company,
    DateOnly Day,
    decimal Value,
    int People,
    bool Received,
    string? Note,
    string? Number,
    DateTimeOffset At)
{
    /// <summary>Whether one of these companies bought it. A sale whose buyer has no portal yet is of none.</summary>
    public bool IsOfAny(IReadOnlySet<Guid> companies) => CompanyId is { } id && companies.Contains(id);
}
