using SipatOnline.BuildingBlocks.Domain;

namespace SipatOnline.Tenancy.Application.Orders;

/// <summary>
/// A charge made by the gateway: its id there, its page, the boleto's file, for Pix the code to copy, until when it can be
/// paid, and the boleto itself when it is one.
/// </summary>
public sealed record PaymentCharge(string Id, string? PageUrl, string? BoletoUrl, string? PixCode, DateTimeOffset? Until = null,
    BoletoSlip? Boleto = null)
{
    public bool IsOverAt(DateTimeOffset now) => Until <= now;

    /// <summary>The page to pay at, while it still takes the payment: over, the buyer is to ask for another one.</summary>
    public string? PageAt(DateTimeOffset now) => IsOverAt(now) ? null : PageUrl;

    /// <summary>The last day it can be paid, as a calendar in Brazil says it.</summary>
    public DateOnly? LastDay => Until is { } until ? DateOnly.FromDateTime(until.ToOffset(Brasilia.Offset).AddTicks(-1).DateTime) : null;
}
