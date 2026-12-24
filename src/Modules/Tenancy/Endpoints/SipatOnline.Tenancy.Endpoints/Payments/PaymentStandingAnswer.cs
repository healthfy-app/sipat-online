using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Endpoints.Payments;

/// <summary>What the gateway says is still missing in the account, when it was asked just now.</summary>
internal sealed record PaymentStandingAnswer(string? Approval, bool? HasPixKey, bool IsNotified)
{
    public static PaymentStandingAnswer? Of(PaymentStanding? standing) =>
        standing is null ? null : new PaymentStandingAnswer(standing.Approval?.ToString(), standing.HasPixKey, standing.IsNotified);
}
