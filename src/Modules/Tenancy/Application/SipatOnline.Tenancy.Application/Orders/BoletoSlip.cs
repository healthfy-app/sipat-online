namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>A boleto as the bank registered it: the line of 47 digits that is typed to pay it, and the day it falls due.</summary>
public sealed record BoletoSlip(string Line, DateOnly DueOn)
{
    /// <summary>The fixed length of the line of a bank's boleto.</summary>
    public const int LineLength = 47;

    /// <summary>The line as a boleto prints it, in groups that can be read aloud.</summary>
    public string Text => Line.Length != LineLength
        ? Line
        : $"{Line[..5]}.{Line[5..10]} {Line[10..15]}.{Line[15..21]} {Line[21..26]}.{Line[26..32]} {Line[32]} {Line[33..]}";

    /// <summary>
    /// The 44 digits of the bar code, or null for a line of another kind. They are the line's own in another order, without
    /// the check digit of each of its three first fields: the bank, the check digit of the whole, the day and the value, and
    /// the 25 digits the bank uses as it wants.
    /// </summary>
    public string? Bars => Line.Length != LineLength || Line.Any(character => !char.IsAsciiDigit(character))
        ? null
        : string.Concat(Line[..4], Line[32..], Line[4..9], string.Concat(Line[10..20], Line[21..31]));
}
