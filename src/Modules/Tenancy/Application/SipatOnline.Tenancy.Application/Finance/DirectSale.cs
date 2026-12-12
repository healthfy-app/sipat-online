namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>
/// A sale the operation made outside the site and wrote down by hand. It keeps the company's name as it was, since the
/// sale outlives the company. <see cref="Day"/> is when the money came in or, while it has not, when it is due.
/// </summary>
public sealed record DirectSale(
    Guid Id,
    Guid CompanyId,
    string Company,
    decimal Value,
    int People,
    DateOnly Day,
    bool Received,
    string? Note,
    DateTimeOffset CreatedAt);
