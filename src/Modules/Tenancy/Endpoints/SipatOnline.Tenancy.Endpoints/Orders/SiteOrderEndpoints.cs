using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Domain;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Entries;
using SipatOnline.Tenancy.Application.Orders;
using SipatOnline.Tenancy.Application.Orders.Boletos;
using SipatOnline.Tenancy.Application.Orders.Buyers;
using SipatOnline.Tenancy.Application.Orders.Charging;
using SipatOnline.Tenancy.Application.Orders.Renewals;
using SipatOnline.Tenancy.Domain.Orders;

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
        MapPaying(site);
        MapWhatTheOrderGives(site);
        MapWhoIsBuying(site);
        MapPaymentNotice(site);
        MapOrderList(endpoints);
        MapRenewalTicket(endpoints);
        return endpoints;
    }

    /// <summary>The ways to pay that are on, the order, how it stands, and another way to pay it.</summary>
    private static void MapPaying(RouteGroupBuilder site)
    {
        site.MapGet("/payments", async (IUseCase<GetPaymentsStateQuery, PaymentsState> read, CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetPaymentsStateQuery(), cancellationToken)).ToHttp(state => TypedResults.Ok(PaymentsStateAnswer.Of(state))))
            .RequireRateLimiting(ReadPolicy)
            .WithName("SitePaymentsState");

        site.MapPost("/orders", async (
                SiteOrderRequest command, HttpContext context, IUseCase<PlaceSiteOrderCommand, SiteOrderView> place, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await place.HandleAsync(command.From(Address(context)), cancellationToken)).ToHttp(order => Shown(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("PlaceSiteOrder");

        site.MapPost("/orders/status", async (
                GetSiteOrderQuery query, IUseCase<GetSiteOrderQuery, SiteOrderView> find, TimeProvider clock, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(order => Shown(order, clock)))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteOrderStatus");

        site.MapPost("/orders/method", async (
                PaymentMethodRequest command, HttpContext context, IUseCase<ChangePaymentMethodCommand, SiteOrderView> change, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await change.HandleAsync(new ChangePaymentMethodCommand(command.Ticket, command.Method, Address(context)), cancellationToken))
                .ToHttp(order => Shown(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ChangeSiteOrderMethod");
    }

    /// <summary>What whoever holds the order's ticket takes from it: the file of the boleto and, once it may open, the portal.</summary>
    private static void MapWhatTheOrderGives(RouteGroupBuilder site)
    {
        // the gateway gives the file to the account only, so it comes through here, for whoever holds the order's ticket
        site.MapPost("/orders/boleto", async (
                GetBoletoFileQuery query, HttpContext context, IUseCase<GetBoletoFileQuery, BoletoFile> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(file =>
            {
                context.Response.Headers.CacheControl = "private, no-store";
                return TypedResults.File(file.Content, "application/pdf", file.Name);
            }))
            .HandsOver("application/pdf")
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteOrderBoleto");

        site.MapPost("/orders/activate", async (
                ActivateSiteOrderCommand command, IUseCase<ActivateSiteOrderCommand, SiteOrderView> activate, TimeProvider clock,
                CancellationToken cancellationToken) =>
            (await activate.HandleAsync(command, cancellationToken)).ToHttp(order => Shown(order, clock)))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ActivateSiteOrder");
    }

    /// <summary>What the checkout asks about the buyer before there is an order.</summary>
    private static void MapWhoIsBuying(RouteGroupBuilder site)
    {
        // the checkout of another SIPAT reads, by the ticket the panel gave, the company and who bought last; nothing else of it
        site.MapPost("/orders/renewal", async (
                GetRenewalQuery query, IUseCase<GetRenewalQuery, RenewalCheckout> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(renewal => TypedResults.Ok(RenewalCheckoutAnswer.Of(renewal))))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteRenewal");

        // the checkout of a partner's new company reads, by the ticket the partner's panel gave, whose purchase it is: its name and the resale table
        site.MapPost("/orders/partner", async (
                GetPartnerPurchaseQuery query, IUseCase<GetPartnerPurchaseQuery, string> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(partner => TypedResults.Ok(new PartnerCheckoutAnswer(partner, PlanPrices.Resale))))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SitePartnerPurchase");

        // the common checkout warns a customer who buys again: only whether the CNPJ bought before comes out, never which company,
        // and the purchase goes on; joining it to the company is the operation's
        site.MapPost("/orders/known-company", async (
                KnownCompanyQuery query, IUseCase<KnownCompanyQuery, bool> check, CancellationToken cancellationToken) =>
            (await check.HandleAsync(query, cancellationToken)).ToHttp(known => TypedResults.Ok(new KnownBuyerAnswer(known))))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteKnownCompany");
    }

    /// <summary>
    /// The gateway says a payment changed. Only a forged notice and a gateway that is away are refused. One that is lost is
    /// made up for by SettleWaitingOrders, but for a payment given back after the portal is open: there only the notice tells.
    /// </summary>
    private static void MapPaymentNotice(RouteGroupBuilder site) =>
        site.MapPost("/payments/asaas", async (
                AsaasNotice notice, HttpContext context, IUseCase<ReceivePaymentNoticeCommand, Done> receive, CancellationToken cancellationToken) =>
            (await receive.HandleAsync(new ReceivePaymentNoticeCommand(context.Request.Headers[NoticeHeader].ToString(), notice.Payment?.Id), cancellationToken))
                .ToHttp(_ => TypedResults.Ok()))
            .RequireRateLimiting(NoticePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(65_536))
            .WithName("AsaasPaymentNotice");

    /// <summary>The orders as the operation reads them. No page asked is the whole list, which the pages already open before the last deploy still read.</summary>
    private static void MapOrderList(IEndpointRouteBuilder endpoints) =>
        endpoints.MapGet("/api/platform/site-orders", async Task<IResult> (
                [AsParameters] SiteOrderListRequest asked, IUseCase<ReadSiteOrderPageQuery, Page<EntryLine>> read,
                IUseCase<ListSiteOrdersQuery, IReadOnlyList<EntryLine>> list, CancellationToken cancellationToken) =>
            asked.Page() is { } page
                ? (await read.HandleAsync(new ReadSiteOrderPageQuery(asked.Filter(), page), cancellationToken)).ToHttp(found => TypedResults.Ok(OrderPageAnswer.Of(found)))
                : (await list.HandleAsync(new ListSiteOrdersQuery(), cancellationToken)).ToHttp(lines => TypedResults.Ok(lines.Select(OrderLineAnswer.Of))))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Platform operations")
            .Produces<OrderPageAnswer>()
            .WithName("ListSiteOrders");

    /// <summary>"Fazer outra SIPAT" in the panel: the site's checkout for this company. A closed company's administrator still asks it.</summary>
    private static void MapRenewalTicket(IEndpointRouteBuilder endpoints) =>
        endpoints.MapPost("/api/admin/renewals", async (
                IUseCase<IssueRenewalTicketCommand, string> issue, CancellationToken cancellationToken) =>
            (await issue.HandleAsync(new IssueRenewalTicketCommand(), cancellationToken)).ToHttp(url => TypedResults.Ok(new CheckoutAnswer(url))))
            .RequireAuthorization("ManageCompany")
            .WhenCompanyCloses(StillAnswers.Administrators)
            .WithTags("Company renewal")
            .WithName("IssueRenewalTicket");

    private static Ok<SiteOrderAnswer> Shown(SiteOrderView order, TimeProvider clock) => TypedResults.Ok(SiteOrderAnswer.Of(order, clock.GetUtcNow()));

    /// <summary>
    /// The address the request came from, as the proxy in front tells it (UseForwardedHeaders): the ceiling of the boletos
    /// counts by it. It is never one the page sends.
    /// </summary>
    private static string? Address(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString() : null;
}
