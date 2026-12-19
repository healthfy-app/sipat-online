namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>One company of the partner, as its card on the panel shows it.</summary>
/// <param name="CurrentTraining">The published training whose dates hold today; without one, the last that ended.</param>
public sealed record PartnerCompanyCard(
    Guid Id,
    string Key,
    string Name,
    string? LogoReference,
    string Plan,
    int People,
    int? MaxPeople,
    string? CurrentTraining,
    DateTimeOffset? CurrentTrainingStartsAt,
    DateTimeOffset? CurrentTrainingEndsAt,
    bool IsActive,
    bool IsDemo = false);
