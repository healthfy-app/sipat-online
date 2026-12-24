using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Identity.Application.Platform;

namespace SipatOnline.Identity.Endpoints.Platform;

/// <summary>The operation's own accounts: who has the whole platform, and giving it to someone else.</summary>
public static class PlatformOperatorEndpoints
{
    public static IEndpointRouteBuilder MapPlatformOperatorEndpoints(this IEndpointRouteBuilder endpoints)
    {
        var operators = endpoints.MapGroup("/api/platform/operators").WithTags("Platform operations").RequireAuthorization("ManagePlatform");
        operators.MapGet("", async (IUseCase<ListPlatformOperatorsQuery, IReadOnlyList<PlatformOperator>> list, CancellationToken cancellationToken) =>
                (await list.HandleAsync(new ListPlatformOperatorsQuery(), cancellationToken)).ToHttp(value => TypedResults.Ok(value)))
            .WithName("ListPlatformOperators");
        operators.MapPost("", async (CreatePlatformOperatorRequest request, IUseCase<CreatePlatformOperatorCommand, PlatformOperator> create,
                CancellationToken cancellationToken) =>
                (await create.HandleAsync(new CreatePlatformOperatorCommand(request.LoginIdentifier, request.DisplayName, request.InitialPassword), cancellationToken))
                .ToHttp(value => TypedResults.Created($"/api/platform/operators/{value.Id:D}", value)))
            .WithName("CreatePlatformOperator");
        return endpoints;
    }
}
