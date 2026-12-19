namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The partner's panel: its name, its numbers and one card per company.</summary>
public sealed record PartnerPanel(
    Guid PartnerId,
    string Name,
    int Companies,
    int People,
    int TrainingsRunning,
    IReadOnlyList<PartnerCompanyCard> Cards,
    DateTimeOffset? Since = null,
    IReadOnlyList<PartnerPriceRow>? Prices = null);
