using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Tenancy.Application.Payments;

namespace SipatOnline.Tenancy.Endpoints.Payments;

/// <summary>
/// The account that issues the boletos, apart from the one of the Pix and the card: the operation turns it on, sees how it
/// is doing and turns it off. No answer brings a secret.
/// </summary>
public static class BoletoAccountEndpoints
{
    public static IEndpointRouteBuilder MapBoletoAccountEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var account = endpoints.MapGroup("/api/platform/boleto-account").RequireAuthorization("ManagePlatform").WithTags("Platform operations");

        account.MapGet("/", async (IUseCase<GetBoletoAccountQuery, BoletoAccountView> read, CancellationToken cancellationToken) =>
            (await read.HandleAsync(new GetBoletoAccountQuery(), cancellationToken)).ToHttp(Answer))
            .WithName("GetBoletoAccount");

        account.MapPut("/", async (
                TurnBoletoOnCommand command, IUseCase<TurnBoletoOnCommand, BoletoAccountView> turnOn, CancellationToken cancellationToken) =>
            (await turnOn.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("TurnBoletoOn");

        account.MapPost("/check", async (IUseCase<CheckBoletoAccountCommand, BoletoAccountView> check, CancellationToken cancellationToken) =>
            (await check.HandleAsync(new CheckBoletoAccountCommand(), cancellationToken)).ToHttp(Answer))
            .WithName("CheckBoletoAccount");

        account.MapPost("/off", async (
                TurnBoletoOffCommand command, IUseCase<TurnBoletoOffCommand, BoletoAccountView> turnOff, CancellationToken cancellationToken) =>
            (await turnOff.HandleAsync(command, cancellationToken)).ToHttp(Answer))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("TurnBoletoOff");

        return endpoints;
    }

    private static IResult Answer(BoletoAccountView view) => Results.Ok(new
    {
        view.CanKeep,
        view.Connected,
        view.ClientIdEnd,
        view.DueInDays,
        view.ConnectedAt,
        view.Pulse?.AnsweredAt,
        view.Pulse?.ChargedAt,
        FailedAt = view.Pulse?.LastFailedAt,
        Failure = view.Pulse?.LastFailure?.ToString(),
        Failing = view.Pulse is { IsFailing: true },
    });
}
