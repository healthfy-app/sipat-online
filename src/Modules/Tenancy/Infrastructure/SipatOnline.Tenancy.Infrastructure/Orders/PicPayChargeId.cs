using System.Globalization;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// The id the site gives each charge: the order and which charge of it this is, as "…-1". It follows from the order alone, so
/// two clicks, or a try after an answer that was lost, ask for the same charge; and it says whose it is when it comes back.
/// PicPay finds a boleto only by the id it gave it, which is kept after the site's own, as "…-1.…".
/// </summary>
internal static class PicPayChargeId
{
    private const int OrderLength = 32;

    /// <summary>PicPay takes 36 characters: the order, the hyphen and three digits.</summary>
    private const int MostCharges = 999;

    private const char BoletoMark = '.';

    /// <summary>The id of the charge after the order's last one, or null when it had as many as these ids tell apart.</summary>
    public static string? Next(SiteOrder order)
    {
        var last = Own(order.Charge?.Id) is { } own && OrderOf(own) == order.Id
            ? int.Parse(own.AsSpan(OrderLength + 1), CultureInfo.InvariantCulture)
            : 0;
        return last >= MostCharges ? null : string.Create(CultureInfo.InvariantCulture, $"{order.Id:N}-{last + 1}");
    }

    /// <summary>The order of a charge, or null when the charge is not the site's, or is a boleto.</summary>
    public static Guid? OrderOf(string? chargeId) =>
        chargeId is { Length: > OrderLength + 1 and <= OrderLength + 4 } && chargeId[OrderLength] == '-' &&
        chargeId.AsSpan(OrderLength + 1).IndexOfAnyExceptInRange('0', '9') < 0 && Guid.TryParseExact(chargeId[..OrderLength], "N", out var order)
            ? order
            : null;

    /// <summary>The id of a boleto: the site's own and the one PicPay gave it.</summary>
    public static string OfBoleto(string own, Guid boleto) => $"{own}{BoletoMark}{boleto:N}";

    /// <summary>The two ids of a boleto, or null when the charge is not one.</summary>
    public static (string Own, Guid Boleto)? BoletoOf(string? chargeId) =>
        chargeId is not null && Own(chargeId) is { } own && own.Length < chargeId.Length &&
        Guid.TryParseExact(chargeId[(own.Length + 1)..], "N", out var boleto) && OrderOf(own) is not null
            ? (own, boleto)
            : null;

    private static string? Own(string? chargeId) =>
        chargeId?.IndexOf(BoletoMark, StringComparison.Ordinal) is { } mark and >= 0 ? chargeId[..mark] : chargeId;
}
