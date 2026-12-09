using SipatOnline.Identity.Application.Sessions;
using SipatOnline.Infrastructure.Signup;

namespace SipatOnline.Identity.Infrastructure.Adapters;

/// <summary>Asks the signups, which stay outside the module until they move into it (phase 3b-5).</summary>
public sealed class SignupWaitingList(SignupService signups) : IPendingSignups
{
    public Task<bool> IsWaitingAsync(string? loginIdentifier, string? password, CancellationToken cancellationToken) =>
        signups.IsWaitingAsync(loginIdentifier, password, cancellationToken);
}
