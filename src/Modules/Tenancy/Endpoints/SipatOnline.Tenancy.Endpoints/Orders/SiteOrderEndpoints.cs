using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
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

    /// <summary>A card is tried a few times a minute from one address: whoever tests stolen cards needs many more.</summary>
    public const string CardPolicy = "site-card-payments";

    private const string BearerPrefix = "Bearer ";

    public static IEndpointRouteBuilder MapSiteOrderEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var site = endpoints.MapGroup(SitePath).AllowAnonymous().WithTags("Site");

        site.MapGet("/payments", async (IPaymentGateway gateway, CancellationToken cancellationToken) =>
            Answer(await gateway.StateAsync(cancellationToken)))
            .RequireRateLimiting(ReadPolicy)
            .WithName("SitePaymentsState");

        site.MapPost("/orders", async (
                PlaceSiteOrderCommand command, IUseCase<PlaceSiteOrderCommand, SiteOrderView> place, CancellationToken cancellationToken) =>
            (await place.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("PlaceSiteOrder");

        site.MapPost("/orders/status", async (
                GetSiteOrderQuery query, IUseCase<GetSiteOrderQuery, SiteOrderView> find, CancellationToken cancellationToken) =>
            (await find.HandleAsync(query, cancellationToken)).ToHttp(Answer))
            .RequireRateLimiting(ReadPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("SiteOrderStatus");

        site.MapPost("/orders/method", async (
                ChangePaymentMethodCommand command, IUseCase<ChangePaymentMethodCommand, SiteOrderView> change, CancellationToken cancellationToken) =>
            (await change.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ChangeSiteOrderMethod");

        // the card itself goes from the buyer's browser to the gateway; what comes here is the token the gateway gave for it
        site.MapPost("/orders/card", async (
                SiteCardRequest card, HttpContext context, IUseCase<PayByCardCommand, SiteOrderView> pay, CancellationToken cancellationToken) =>
            (await pay.HandleAsync(new PayByCardCommand(card.Ticket, card.Token, card.Installments, Address(context)), cancellationToken))
                .ToHttp(Answer))
            .RequireRateLimiting(CardPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("PaySiteOrderByCard");

        site.MapPost("/orders/activate", async (
                ActivateSiteOrderCommand command, IUseCase<ActivateSiteOrderCommand, SiteOrderView> activate, CancellationToken cancellationToken) =>
            (await activate.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .RequireRateLimiting(WritePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ActivateSiteOrder");

        // only a forged notice and a gateway that is away are refused. One that is lost is made up for by SettleWaitingOrders, but
        // for a payment given back after the portal is open: there only the notice tells
        site.MapPost("/payments/picpay", async (
                PicPayNotice notice, HttpContext context, IUseCase<ReceivePaymentNoticeCommand, bool> receive, CancellationToken cancellationToken) =>
            (await receive.HandleAsync(new ReceivePaymentNoticeCommand(NoticeToken(context), notice.Data?.MerchantChargeId), cancellationToken))
                .ToHttp(authentic => authentic ? Results.Ok() : Results.Unauthorized()))
            .RequireRateLimiting(NoticePolicy)
            .WithMetadata(new RequestSizeLimitAttribute(65_536))
            .WithName("PicPayPaymentNotice");

        endpoints.MapGet("/api/platform/site-orders", async (
                IUseCase<ListSiteOrdersQuery, IReadOnlyList<SiteOrder>> list, CancellationToken cancellationToken) =>
            (await list.HandleAsync(new ListSiteOrdersQuery(), cancellationToken)).ToHttp(orders => Results.Ok(orders.Select(order => new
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
            }))))
            .RequireAuthorization("ManagePlatform")
            .WithTags("Platform operations")
            .WithName("ListSiteOrders");

        return endpoints;
    }

    /// <summary>The secret agreed with PicPay, which its documentation shows bare and its own module also takes after "Bearer".</summary>
    private static string NoticeToken(HttpContext context)
    {
        var header = context.Request.Headers.Authorization.ToString();
        return header.StartsWith(BearerPrefix, StringComparison.OrdinalIgnoreCase) ? header[BearerPrefix.Length..] : header;
    }

    /// <summary>
    /// The address the request came from, as the proxy in front tells it (UseForwardedHeaders): the gateway's fraud check asks
    /// for it. It is never one the page sends.
    /// </summary>
    private static string? Address(HttpContext context) =>
        context.Connection.RemoteIpAddress is { } address ? (address.IsIPv4MappedToIPv6 ? address.MapToIPv4() : address).ToString() : null;

    /// <summary>
    /// What the site may know of the payments, field by field: the card's terms travel to every buyer's browser and are no
    /// secret, and nothing else of the account ever comes along by accident.
    /// </summary>
    private static IResult Answer(PaymentsState state) => Results.Ok(new
    {
        state.On,
        state.Test,
        Card = state.Card is { } card ? new { card.Merchant, card.Token, card.Installments } : null,
    });

    /// <summary>What the buyer's page shows; the CNPJ and the phone stay here.</summary>
    private static IResult Answer(SiteOrderView view) => Results.Ok(new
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
        view.Order.Charge?.PageUrl,
        view.Order.Charge?.BoletoUrl,
        view.Order.Charge?.PixCode,
        view.Confirming,
    });
}
