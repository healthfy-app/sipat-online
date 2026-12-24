using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Application.Signup.Desk;
using SipatOnline.Tenancy.Contracts;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>The places of the company, as the Tenancy module counts them.</summary>
public sealed class TenancySignupSeats(ICompanySeats seats) : ISignupSeats
{
    public Task<DomainError?> RefusalAsync(TenantId tenant, int adding, bool told, CancellationToken cancellationToken) =>
        seats.RefusalAsync(tenant.Value, adding, told, cancellationToken);
}
