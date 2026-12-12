namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The last signs of the account: a notice that came in, an answer of the gateway, a failure with its reason, a charge it
/// made and one it did not. The charges are apart: an account let in does not make up for a charge that was not made, since
/// the gateway may take the credentials and have the checkout turned off.
/// </summary>
public sealed record PaymentPulse(DateTimeOffset? NoticeAt, DateTimeOffset? AnsweredAt, DateTimeOffset? FailedAt, PaymentFailure? Failure,
    DateTimeOffset? ChargedAt = null, DateTimeOffset? ChargeFailedAt = null)
{
    /// <summary>What is wrong now: a failure counts until the gateway does again what it did not do.</summary>
    public PaymentFailure? Trouble => IsAfter(FailedAt, AnsweredAt) ? Failure : IsAfter(ChargeFailedAt, ChargedAt) ? PaymentFailure.Charge : null;

    public bool IsFailing => Trouble is not null;

    /// <summary>The failure to tell about: the one going on, or else the last there was.</summary>
    public PaymentFailure? LastFailure => Trouble ?? (IsAfter(ChargeFailedAt, FailedAt) ? PaymentFailure.Charge : Failure);

    public DateTimeOffset? LastFailedAt => LastFailure is PaymentFailure.Charge ? ChargeFailedAt : FailedAt;

    private static bool IsAfter(DateTimeOffset? moment, DateTimeOffset? other) => moment is { } one && (other is not { } another || one > another);
}
