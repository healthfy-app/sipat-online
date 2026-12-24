using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>The boleto on the buyer's page: the line to copy and to read, the bars to scan, and until when it can be paid.</summary>
internal sealed record SiteBoletoAnswer(string Line, string Text, string? Bars, DateOnly DueOn, DateOnly? LastDay, bool Overdue, bool Over)
{
    public static SiteBoletoAnswer? Of(SiteOrder order, DateTimeOffset now) => order.Charge is { Boleto: { } slip } charge
        ? new SiteBoletoAnswer(slip.Line, slip.Text, slip.Bars, slip.DueOn, charge.LastDay, order.IsOverdueAt(now), charge.IsOverAt(now))
        : null;
}
