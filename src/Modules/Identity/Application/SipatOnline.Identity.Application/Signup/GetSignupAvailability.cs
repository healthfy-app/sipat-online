using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.Identity.Domain.Signup;

namespace SipatOnline.Identity.Application.Signup;

/// <summary>The company has a way to sign up now, its login page's own or a link taking people: the login page offers it.</summary>
public sealed class GetSignupAvailability(ITenantContext tenantContext, ISignupLinks links, TimeProvider clock)
    : IUseCase<GetSignupAvailabilityQuery, SignupAvailability>
{
    public async Task<Result<SignupAvailability>> HandleAsync(GetSignupAvailabilityQuery query, CancellationToken cancellationToken) =>
        Result<SignupAvailability>.Success(tenantContext.CurrentTenantId is { IsEmpty: false } tenant
            ? await links.AvailabilityAsync(tenant, clock.GetUtcNow(), cancellationToken)
            : new SignupAvailability(false, false));
}
