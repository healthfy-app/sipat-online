using SipatOnline.Tenancy.Application.Appearance;

namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>The new look of the partner's own address.</summary>
public sealed record ChangePartnerAppearanceCommand(ChangeCompanyAppearanceCommand Look);
