namespace SipatOnline.Tenancy.Application.Market;

public sealed record RegisterMarketCompaniesCommand(IReadOnlyList<RegisterMarketCompanyCommand> Companies);
