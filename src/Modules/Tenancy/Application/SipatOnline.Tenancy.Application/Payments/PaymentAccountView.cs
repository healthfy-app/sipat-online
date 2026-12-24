using SipatOnline.Tenancy.Domain.Payments;

namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// What the operation sees of the account: never a secret, only the end of the key, to tell one from another. How it stands
/// at the gateway comes only when the gateway was asked just now.
/// </summary>
public sealed record PaymentAccountView(bool CanKeep, bool Connected, bool Test, string? KeyEnd, DateTimeOffset? ConnectedAt,
    PaymentWays? Ways = null, PaymentPulse? Pulse = null, PaymentStanding? Standing = null)
{
    private const int Shown = 4;

    public static PaymentAccountView Of(bool canKeep, PaymentAccount? account, PaymentPulse? pulse = null, PaymentStanding? standing = null) =>
        account is null
            ? new PaymentAccountView(canKeep, false, false, null, null)
            : new PaymentAccountView(canKeep, true, account.IsTest, account.ApiKey[^Shown..], account.ConnectedAt, account.Ways, pulse, standing);
}
