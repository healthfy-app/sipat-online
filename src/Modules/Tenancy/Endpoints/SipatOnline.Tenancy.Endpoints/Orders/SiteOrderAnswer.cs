using Microsoft.AspNetCore.Http;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>What the site is told, field by field, so that nothing else of an order or of an account ever comes along by accident.</summary>
internal static class SiteOrderAnswer
{
    /// <summary>The ways to pay.</summary>
    public static IResult Of(PaymentsState state) => Results.Ok(new
    {
        state.On,
        state.Pix,
        state.Boleto,
        state.Test,
        state.Card,
    });

    /// <summary>What the buyer's page shows; the CNPJ and the phone stay here.</summary>
    public static IResult Of(SiteOrderView view, TimeProvider clock) => Results.Ok(new
    {
        view.Ticket,
        view.Order.Number,
        Status = view.Order.Status.ToString(),
        Plan = view.Order.Plan.ToString(),
        view.Order.People,
        view.Order.Value,
        view.Order.Buyer.Company,
        view.Order.Buyer.Key,
        view.Order.Buyer.Email,
        Method = view.Order.Method.ToString(),
        PageUrl = view.Order.Charge?.PageAt(clock.GetUtcNow()),
        view.Order.Charge?.BoletoUrl,
        view.Order.Charge?.PixCode,
        Boleto = view.Order.Charge is { Boleto: { } slip } charge
            ? new
            {
                slip.Line,
                slip.Text,
                slip.Bars,
                slip.DueOn,
                charge.LastDay,
                Overdue = view.Order.IsOverdueAt(clock.GetUtcNow()),
                Over = charge.IsOverAt(clock.GetUtcNow()),
            }
            : null,
        Entry = view.Order.Entry.ToString(),
        Opened = view.Order.CompanyId is not null,
        // another SIPAT of a company that exists: there is no password to create, the buyer comes in with theirs
        Renewal = view.Order.IsRenewal,
        RenewedUntil = view.Order.RenewedAccessUntil,
    });
}
