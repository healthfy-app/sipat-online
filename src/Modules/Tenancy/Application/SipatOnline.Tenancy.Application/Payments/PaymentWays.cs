namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>
/// The ways to pay the operation turned on for the site, all of the same account, and how many days a boleto has to fall
/// due. A card always pays the whole price at once.
/// </summary>
public sealed record PaymentWays(bool Pix, bool Boleto, bool Card, int DueInDays)
{
    public const int FewestDays = 1;

    public const int MostDays = 30;

    public bool HasAny => Pix || Boleto || Card;

    public bool IsTerm => DueInDays is >= FewestDays and <= MostDays;
}
