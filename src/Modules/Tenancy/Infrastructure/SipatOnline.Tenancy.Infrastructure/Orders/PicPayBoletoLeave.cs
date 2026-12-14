namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// What came of taking a loose boleto back: whether it is gone, its id when PicPay took it back now, and whether the order
/// may be charged in another way.
/// </summary>
internal sealed record PicPayBoletoLeave(bool IsGone, bool MayCharge, Guid? Boleto = null)
{
    /// <summary>It is there, and may still be paid.</summary>
    public static PicPayBoletoLeave Stays { get; } = new(false, false);

    /// <summary>There is none.</summary>
    public static PicPayBoletoLeave None { get; } = new(true, true);

    /// <summary>Nobody knows whether it was issued, and PicPay does not say: a buyer who has no boleto is not held back by it, and it is asked about again later.</summary>
    public static PicPayBoletoLeave Unknown { get; } = new(false, true);

    public static PicPayBoletoLeave Taken(Guid boleto) => new(true, true, boleto);
}
