namespace SipatOnline.Tenancy.Application.Finance;

/// <summary>A company expected to buy again, a year after a sale that no later sale has renewed.</summary>
public sealed record ExpectedRenewal(Guid CompanyId, string Company, DateOnly Day, int People, RenewalAmount Amount);
