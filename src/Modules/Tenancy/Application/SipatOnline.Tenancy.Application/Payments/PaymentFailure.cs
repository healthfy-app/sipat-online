namespace SipatOnline.Tenancy.Application.Payments;

/// <summary>What went wrong the last time the gateway was asked for something.</summary>
public enum PaymentFailure
{
    /// <summary>It did not answer.</summary>
    Silent,

    /// <summary>It does not let the account in any more.</summary>
    Refused,

    /// <summary>It did not make a charge for a buyer.</summary>
    Charge,
}
