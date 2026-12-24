using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Endpoints.Payments;

/// <summary>The ways to pay the operation turned on, and how many days a boleto has.</summary>
internal sealed record PaymentWaysAnswer(bool Pix, bool Boleto, bool Card, int DueInDays)
{
    public static PaymentWaysAnswer? Of(PaymentWays? ways) => ways is null ? null : new PaymentWaysAnswer(ways.Pix, ways.Boleto, ways.Card, ways.DueInDays);
}
