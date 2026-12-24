using SipatOnline.Tenancy.Domain.Finance;

namespace SipatOnline.Tenancy.Application.Finance;

public sealed record ChangeDirectSaleCommand(Guid Id, DirectSaleTerms Terms);
