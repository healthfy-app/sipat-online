namespace SipatOnline.Tenancy.Application.Partners;

/// <summary>Puts the company under that partner; with no partner, takes it from the one it has.</summary>
public sealed record LinkCompanyToPartnerCommand(Guid CompanyId, Guid? PartnerId);
