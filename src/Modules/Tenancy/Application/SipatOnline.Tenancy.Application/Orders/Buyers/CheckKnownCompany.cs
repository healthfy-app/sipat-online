using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Tenancy.Domain.Tenants;

namespace SipatOnline.Tenancy.Application.Orders.Buyers;

/// <summary>
/// Whether the CNPJ typed in the common checkout is of a customer, compared without the punctuation: the checkout warns and
/// lets the purchase go on. Only yes or no comes out, never the company's name nor its address; a CNPJ that is not one is not
/// a customer's.
/// </summary>
public sealed class CheckKnownCompany(IKnownCompanies known) : IUseCase<KnownCompanyQuery, bool>
{
    public async Task<Result<bool>> HandleAsync(KnownCompanyQuery query, CancellationToken cancellationToken) =>
        Result<bool>.Success(Cnpj.Normalize(query.Cnpj) is { } cnpj && (await known.OfAsync([cnpj], cancellationToken)).Count > 0);
}
