using System.Globalization;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Infrastructure.Orders;

/// <summary>
/// A boleto as PicPay answers it: its own id, the site's, the line to pay it and where it stands. What was paid comes only
/// in the list. The days are read as they were written: one that cannot be read does not lose the boleto.
/// </summary>
internal sealed record PicPayBoleto(Guid CorrelationId, string? Status, decimal Value, string? DueDate, string? IdentificationField, string? ExternalId,
    decimal? PaidValue)
{
    private const string Day = "yyyy-MM-dd";

    public decimal Whole => PaidValue ?? Value;

    /// <summary>Received is paid: the bank told of the payment. Paid is the same with the money already in the account.</summary>
    public PaymentState State => Status?.ToUpperInvariant() switch
    {
        "RECEIVED" or "PAID" => PaymentState.Paid,
        "REJECTED" or "FAILED" or "WRITTEN_OFF" or "EXPIRED" => PaymentState.Ended,
        _ => PaymentState.Waiting,
    };

    /// <summary>It will never be paid, as one the banks did not register.</summary>
    public bool IsOver => State == PaymentState.Ended;

    /// <summary>The digits of the line, or null when there are not as many as a boleto has.</summary>
    public string? Line
    {
        get
        {
            var digits = string.Concat((IdentificationField ?? string.Empty).Where(char.IsAsciiDigit));
            return digits.Length == BoletoSlip.LineLength ? digits : null;
        }
    }

    public DateOnly? DueOn =>
        DueDate is { Length: >= 10 } text && DateOnly.TryParseExact(text[..Day.Length], Day, CultureInfo.InvariantCulture, DateTimeStyles.None, out var day)
            ? day
            : null;
}
