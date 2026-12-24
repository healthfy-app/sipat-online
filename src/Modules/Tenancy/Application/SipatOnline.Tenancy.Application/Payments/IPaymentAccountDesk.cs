using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// What the server does by itself at the account, so that the operation has nothing to configure there but the key. None of
/// it throws: a charge does not depend on it, and the answer says what is missing.
/// </summary>
public interface IPaymentAccountDesk
{
    /// <summary>
    /// Sees that the notices of the payments come to the site, registering them when they do not, and tells how the account
    /// stands. An account just connected (<paramref name="isNew"/>) has another token, so its notices are registered again.
    /// </summary>
    Task<PaymentStanding> PrepareAsync(PaymentAccount account, bool isNew, CancellationToken cancellationToken);

    /// <summary>The site leaves the account: its notices are taken away.</summary>
    Task LeaveAsync(PaymentAccount account, CancellationToken cancellationToken);
}
