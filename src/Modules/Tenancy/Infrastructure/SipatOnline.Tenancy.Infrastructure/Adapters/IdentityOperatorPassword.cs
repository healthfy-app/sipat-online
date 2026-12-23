using SipatOnline.Identity.Contracts;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Infrastructure.Adapters;

/// <summary>The operator's password, asked again by the Identity module, which keeps it.</summary>
public sealed class IdentityOperatorPassword(ISignedInPassword signedIn) : IOperatorPassword
{
    public Task<bool> IsRightAsync(string? userId, string? password, CancellationToken cancellationToken) =>
        signedIn.IsRightAsync(userId, password, cancellationToken);
}
