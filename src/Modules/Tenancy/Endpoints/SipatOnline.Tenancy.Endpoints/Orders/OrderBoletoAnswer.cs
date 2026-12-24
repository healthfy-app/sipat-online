using SipatOnline.Tenancy.Application.Entries;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>The boleto of an order in the operation's lists. One that is over can no longer be paid.</summary>
internal sealed record OrderBoletoAnswer(string Text, DateOnly DueOn, DateOnly? LastDay, bool Over)
{
    public static OrderBoletoAnswer? Of(EntryLine line) => line.Order.Charge is { Boleto: { } slip } charge
        ? new OrderBoletoAnswer(slip.Text, slip.DueOn, charge.LastDay, line.IsOver)
        : null;
}
