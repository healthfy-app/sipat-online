using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using SipatOnline.BuildingBlocks.Application;
using SipatOnline.BuildingBlocks.Endpoints;
using SipatOnline.Sipats.Application.TrainingLinks;

namespace SipatOnline.Sipats.Endpoints.TrainingLinks;

/// <summary>Where the link of a training leads, for whoever opens it at an address that is not its company's.</summary>
public static class TrainingLinkEndpoints
{
    public const string RateLimitPolicy = "training-links";

    public static IEndpointRouteBuilder MapTrainingLinkEndpoints(this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapGet("/api/training-links/{sipatId:guid}", async (
                Guid sipatId,
                IUseCase<GetTrainingAddressQuery, TrainingAddress> getAddress,
                CancellationToken cancellationToken) =>
            // one answer for a training that is not there, is not out yet or has no address to give: nothing says which
            (await getAddress.HandleAsync(new GetTrainingAddressQuery(sipatId), cancellationToken)).ToHttp(address => TypedResults.Ok(address)))
            .AllowAnonymous()
            .RequireRateLimiting(RateLimitPolicy)
            .WithTags("Learning");
        return endpoints;
    }
}
