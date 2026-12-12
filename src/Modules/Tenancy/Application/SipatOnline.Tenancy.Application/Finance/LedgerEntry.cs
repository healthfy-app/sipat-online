namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A sale as the report counts it, whether written by hand or paid on the site.</summary>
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
    DateTimeOffset At);
