using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

public sealed record RegisterDirectSaleCommand(Guid CompanyId, DirectSaleTerms Terms);
