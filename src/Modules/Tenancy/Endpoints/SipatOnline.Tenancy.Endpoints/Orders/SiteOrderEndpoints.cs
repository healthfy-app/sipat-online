using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;

namespace SipatOnline.Tenancy.Endpoints.Orders;

/// <summary>
/// The purchase on the site. There is no session: whoever made an order holds its ticket, which travels in the body and
/// never in an address, so it stays out of the logs. The operation reads the orders.
/// </summary>
public static class SiteOrderEndpoints
{
    /// <summary>What the site and the gateway write to: no session, so no CSRF token; a limit per address and a small body instead.</summary>
    public const string SitePath = "/api/site";

    public const string WritePolicy = "site-orders";

    public const string ReadPolicy = "site-order-status";

    public const string NoticePolicy = "site-payment-notices";

    /// <summary>Where Asaas puts the token the server gave it for the notices.</summary>
    private const string NoticeHeader = "asaas-access-token";

    public static IEndpointRouteBuilder MapSiteOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var site = endpoints.MapGroup(SitePath).AllowAnonymous().WithTags("Site");

        site.MapGet("/payments", async (IPaymentGateway gateway, CancellationToken cancellationToken) =>
            SiteOrderAnswer.Of(await gateway.StateAsync(cancellationToken)))
            .RequireRateLimiting(ReadPolicy)
            .WithName("SitePaymentsState");

        site.MapPost("/orders", async (
                SiteOrderRequest command, HttpContext context, IUseCase<PlaceSiteOrderCommand, SiteOrderView> place, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await place.HandleAsync(command.From(Address(context)), cancellationToken)).ToHttp(order => SiteOrderAnswer.Of(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("PlaceSiteOrder");

        site.MapPost("/orders/status", async (
                GetSiteOrderQuery query, IUseCase<GetSiteOrderQuery, SiteOrderView> find, TimeProvider clock, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(order => SiteOrderAnswer.Of(order, clock)))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteOrderStatus");

        site.MapPost("/orders/method", async (
                PaymentMethodRequest command, HttpContext context, IUseCase<ChangePaymentMethodCommand, SiteOrderView> change, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangePaymentMethodCommand(command.Ticket, command.Method, Address(context)), cancellationToken))
                .ToHttp(order => SiteOrderAnswer.Of(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ChangeSiteOrderMethod");

        // the gateway gives the file to the account only, so it comes through here, for whoever holds the order's ticket
        site.MapPost("/orders/boleto", async (
                GetBoletoFileQuery query, HttpContext context, IUseCase<GetBoletoFileQuery, BoletoFile> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(file =>
            {
                context.Response.Headers.CacheControl = "private, no-store";
                return Results.File(file.Content, "application/pdf", file.Name);
            }))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteOrderBoleto");

        site.MapPost("/orders/activate", async (
                ActivateSiteOrderCommand command, IUseCase<ActivateSiteOrderCommand, SiteOrderView> activate, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await activate.HandleAsync(command, cancellationToken)).ToHttp(order => SiteOrderAnswer.Of(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ActivateSiteOrder");

        // the checkout of another SIPAT reads, by the ticket the panel gave, the company and who bought last; nothing else of it
        site.MapPost("/orders/renewal", async (
                GetRenewalQuery query, IUseCase<GetRenewalQuery, RenewalCheckout> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(renewal => Results.Ok(new
            {
                renewal.Company,
                renewal.Key,
                renewal.Cnpj,
                renewal.Name,
                renewal.Email,
                // a company of a partner is charged at the partner's table, which the site does not have
                Prices = renewal.Resale ? PlanPrices.Resale : null,
            })))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteRenewal");

        // the checkout of a partner's new company reads, by the ticket the partner's panel gave, whose purchase it is: its name and the resale table
        site.MapPost("/orders/partner", async (
                GetPartnerPurchaseQuery query, IUseCase<GetPartnerPurchaseQuery, string> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(partner => Results.Ok(new { partner, prices = PlanPrices.Resale })))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SitePartnerPurchase");

        // the common checkout warns a customer who buys again: only whether the CNPJ bought before comes out, never which company,
        // and the purchase goes on; joining it to the company is the operation's
        site.MapPost("/orders/known-company", async (
                KnownCompanyQuery query, IUseCase<KnownCompanyQuery, bool> check, CancellationToken cancellationToken) =>
            (await check.HandleAsync(query, cancellationToken)).ToHttp(known => Results.Ok(new { known })))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteKnownCompany");

        // only a forged notice and a gateway that is away are refused. One that is lost is made up for by SettleWaitingOrders, but
        // for a payment given back after the portal is open: there only the notice tells
        site.MapPost("/payments/asaas", async (
                AsaasNotice notice, HttpContext context, IUseCase<ReceivePaymentNoticeCommand, Done> receive, CancellationToken cancellationToken) =>
            (await receive.HandleAsync(new ReceivePaymentNoticeCommand(context.Request.Headers[NoticeHeader].ToString(), notice.Payment?.Id), cancellationToken))
                .ToHttp(_ => Results.Ok()))
            .RequireRateLimiting(NoticePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(65_536))
            .WithName("AsaasPaymentNotice");

        endpoints.MapGet("/api/platform/site-orders", async (
                IUseCase<ListSiteOrdersQuery, IReadOnlyList<EntryLine>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSiteOrdersQuery(), cancellationToken)).ToHttp(lines => Results.Ok(lines.Select(Sale))))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Platform operations")
            .WithName("ListSiteOrders");

        // "Fazer outra SIPAT" in the panel: the site's checkout for this company. A closed company's administrator still asks it
        endpoints.MapPost("/api/admin/renewals", async (
                IUseCase<IssueRenewalTicketCommand, string> issue, CancellationToken cancellationToken) =>
            (await issue.HandleAsync(new IssueRenewalTicketCommand(), cancellationToken)).ToHttp(url => Results.Ok(new { url })))
            .RequireAuthorization("ManageCompany")
            .WhenCompanyCloses(StillAnswers.Administrators)
            .WithTags("Company renewal")
            .WithName("IssueRenewalTicket");

        return endpoints;
    }

    /// <summary>A sale as the operation's list reads it, with the company of the customer whose CNPJ bought before it.</summary>
    private static object Sale(EntryLine line)
    {
        var order = line.Order;
        return new
        {
            order.Id,
            order.Number,
            order.CreatedAt,
            Status = order.Status.ToString(),
            Plan = order.Plan.ToString(),
            order.People,
            order.Value,
            order.Buyer.Company,
            order.Buyer.Cnpj,
            order.Buyer.Key,
            order.Buyer.Name,
            order.Buyer.Email,
            order.Buyer.Phone,
            Method = order.Method.ToString(),
            order.PaidAt,
            order.CompanyId,
            Renewal = order.IsRenewal,
            // a company let in before its boleto was paid owes it, by this day
            LetIn = order is { Entry: EntryStatus.Allowed, CompanyId: not null },
            KeptOut = !order.IsLetIn,
            DueOn = order.Charge?.Boleto?.DueOn,
            // "CNPJ de cliente: {empresa}": the operation may join the order to it, as in Pendentes
            KnownCompany = line.Known is { } known ? new { known.Id, known.Name } : null,
        };
    }

    /// <summary>
    /// The address the request came from, as the proxy in front tells it (UseForwardedHeaders): the ceiling of the boletos
    /// counts by it. It is never one the page sends.
    /// </summary>
    private static string? Address(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString() : null;
}
