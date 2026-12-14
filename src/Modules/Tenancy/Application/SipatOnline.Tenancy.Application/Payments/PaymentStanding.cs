namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// How the account stands at the gateway, for the operation to see what is still missing there: its registration, a Pix key
/// and the notices that tell of a payment in seconds. Null is what the gateway did not say.
/// </summary>
public sealed record PaymentStanding(AccountApproval? Approval, bool? HasPixKey, bool IsNotified);
