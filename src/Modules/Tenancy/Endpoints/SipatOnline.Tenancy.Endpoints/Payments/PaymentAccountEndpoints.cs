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
            (await read.HandleAsync(new GetPaymentAccountQuery(), cancellationToken)).ToHttp(Results.Ok))
            .WithName("GetPaymentAccount");

        platform.MapPut("/payment-account", async (
                ConnectPaymentAccountCommand command, IUseCase<ConnectPaymentAccountCommand, PaymentAccountView> connect, CancellationToken cancellationToken) =>
            (await connect.HandleAsync(command, cancellationToken)).ToHttp(Results.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("ConnectPaymentAccount");

        platform.MapPost("/payment-account/disconnect", async (
                DisconnectPaymentAccountCommand command, IUseCase<DisconnectPaymentAccountCommand, PaymentAccountView> disconnect,
                CancellationToken cancellationToken) =>
            (await disconnect.HandleAsync(command, cancellationToken)).ToHttp(Results.Ok))
            .WithMetadata(new RequestSizeLimitAttribute(4_096))
            .WithName("DisconnectPaymentAccount");

        return endpoints;
    }
}
