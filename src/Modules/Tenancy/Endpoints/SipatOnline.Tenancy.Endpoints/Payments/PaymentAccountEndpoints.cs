using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Endpoints.Payments;

/// <summary>The account that charges for the site: the operation connects it, sees that it is there and takes it away. No answer brings a secret.</summary>
public static class PaymentAccountEndpoints
{
    public static IEndpointRouteBuilder MapPaymentAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var platform = endpoints.MapGroup("/api/platform").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        platform.MapGet("/payment-account", async (IUseCase<GetPaymentAccountQuery, PaymentAccountView> read, CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken)).ToHttp(Answer))
            .WithName("GetPaymentAccount");

        platform.MapPut("/payment-account", async (
                ConnectPaymentAccountCommand command, IUseCase<ConnectPaymentAccountCommand, PaymentAccountView> connect, CancellationToken cancellationToken) =>
            (await connect.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ConnectPaymentAccount");

        platform.MapPost("/payment-account/check", async (IUseCase<CheckPaymentAccountCommand, PaymentAccountView> check, CancellationToken cancellationToken) =>
            (await check.HandleAsync(new CheckPaymentAccountCommand(), cancellationToken)).ToHttp(Answer))
            .WithName("CheckPaymentAccount");

        platform.MapPost("/payment-account/disconnect", async (
                DisconnectPaymentAccountCommand command, IUseCase<DisconnectPaymentAccountCommand, PaymentAccountView> disconnect,
                CancellationToken cancellationToken) =>
            (await disconnect.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("DisconnectPaymentAccount");

        platform.MapPut("/payment-account/card", async (
                TurnCardOnCommand command, IUseCase<TurnCardOnCommand, PaymentAccountView> turnOn, CancellationToken cancellationToken) =>
            (await turnOn.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("TurnCardOn");

        platform.MapPost("/payment-account/card/off", async (
                TurnCardOffCommand command, IUseCase<TurnCardOffCommand, PaymentAccountView> turnOff, CancellationToken cancellationToken) =>
            (await turnOff.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("TurnCardOff");

        return endpoints;
    }

    private static IResult Answer(PaymentAccountView view) => Results.Ok(new
    {
        view.CanKeep,
        view.Connected,
        view.Test,
        view.ClientIdEnd,
        view.ConnectedAt,
        Card = view.Card is { } card ? new { card.Merchant, card.TokenEnd, card.Installments } : null,
        view.Pulse?.NoticeAt,
        view.Pulse?.AnsweredAt,
        view.Pulse?.ChargedAt,
        FailedAt = view.Pulse?.LastFailedAt,
        Failure = view.Pulse?.LastFailure?.ToString(),
        Failing = view.Pulse is { IsFailing: true },
    });
}
