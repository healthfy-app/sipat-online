namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>The last signs of the account: a notice that came in, an answer of the gateway, a charge it made, and a failure with its reason.</summary>
public sealed record PaymentPulse(DateTimeOffset? NoticeAt, DateTimeOffset? AnsweredAt, DateTimeOffset? FailedAt, PaymentFailure? Failure,
    DateTimeOffset? ChargedAt = null)
{
    /// <summary>
    /// A failure counts until the gateway does again what it did not do: an account let in does not make up for a charge that
    /// was not made, since the gateway may take the credentials and have the checkout turned off.
    /// </summary>
    public bool IsFailing => FailedAt is { } failed && ((Failure is PaymentFailure.Charge ? ChargedAt : AnsweredAt) is not { } good || failed > good);
}
